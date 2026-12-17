using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Serialization;
using VeterinerKlinigiMVC.Authentication;
using VeterinerKlinigiMVC.Models.Dtos;
using VeterinerKlinigiMVC.Services;

namespace VeterinerKlinigiMVC.Mcp
{
    public static class VetMcpEndpoint
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            WriteIndented = true
        };

        public static void MapVetMcpServer(this WebApplication app)
        {
            var group = app.MapGroup("/mcp")
                .RequireCors("McpCors")
                .RequireAuthorization(ApiKeyAuthenticationDefaults.CombinedPolicy);

            group.MapPost("", HandlePostAsync);
            group.MapDelete("", () => Results.NoContent());
        }

        private static async Task<IResult> HandlePostAsync(
            HttpContext httpContext,
            IAppointmentService appointmentService,
            IVaccinationService vaccinationService,
            IVeterinarianService veterinarianService)
        {
            JsonDocument doc;
            try
            {
                doc = await JsonDocument.ParseAsync(httpContext.Request.Body);
            }
            catch (JsonException)
            {
                return JsonRpcError(null, -32700, "Geçersiz JSON formatı.");
            }

            using (doc)
            {
                var root = doc.RootElement;
                JsonElement? idElement = root.TryGetProperty("id", out var idProp) ? idProp.Clone() : null;
                var method = root.TryGetProperty("method", out var mProp) ? mProp.GetString() : null;

                if (string.IsNullOrWhiteSpace(method))
                {
                    return JsonRpcError(idElement, -32600, "Geçersiz JSON-RPC isteği: 'method' alanı zorunludur.");
                }

                // Bildirim (id yok) -> 202 Accepted
                if (idElement == null || method.StartsWith("notifications/", StringComparison.OrdinalIgnoreCase))
                {
                    return Results.Accepted();
                }

                if (method == "initialize")
                {
                    var requestedVersion = "2025-03-26";
                    if (root.TryGetProperty("params", out var initParams) &&
                        initParams.TryGetProperty("protocolVersion", out var pv) &&
                        !string.IsNullOrWhiteSpace(pv.GetString()))
                    {
                        requestedVersion = pv.GetString()!;
                    }

                    httpContext.Response.Headers["Mcp-Session-Id"] = Guid.NewGuid().ToString("N");

                    return JsonRpcSuccess(idElement, new
                    {
                        protocolVersion = requestedVersion,
                        capabilities = new
                        {
                            tools = new { listChanged = false }
                        },
                        serverInfo = new
                        {
                            name = "VeterinerKlinigiMVC-MCP",
                            version = "1.0.0"
                        },
                        instructions = "Veteriner Kliniği Randevu ve Hasta Takip MCP sunucusu. Kullanıcıya özel evcil hayvan, aşı takvimi, uygun saat sorgulama ve randevu oluşturma araçlarını sunar."
                    });
                }

                if (method == "ping")
                {
                    return JsonRpcSuccess(idElement, new { });
                }

                if (method == "tools/list")
                {
                    return JsonRpcSuccess(idElement, new { tools = GetToolDefinitions() });
                }

                if (method == "tools/call")
                {
                    if (!root.TryGetProperty("params", out var callParams) ||
                        !callParams.TryGetProperty("name", out var nameProp))
                    {
                        return JsonRpcError(idElement, -32602, "Geçersiz parametre: 'name' alanı zorunludur.");
                    }

                    var toolName = nameProp.GetString() ?? string.Empty;
                    var args = callParams.TryGetProperty("arguments", out var argsProp) && argsProp.ValueKind == JsonValueKind.Object
                        ? argsProp
                        : default;

                    var userId = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
                    var isAdmin = httpContext.User.IsInRole("Admin");
                    var isVeterinarian = httpContext.User.IsInRole("Veteriner");
                    var isStaff = isAdmin || isVeterinarian;

                    var (text, isError) = await InvokeToolAsync(
                        toolName,
                        args,
                        userId,
                        isAdmin,
                        isVeterinarian,
                        isStaff,
                        appointmentService,
                        vaccinationService,
                        veterinarianService);

                    return JsonRpcSuccess(idElement, new
                    {
                        content = new[]
                        {
                            new { type = "text", text }
                        },
                        isError
                    });
                }

                return JsonRpcError(idElement, -32601, $"Desteklenmeyen yöntem: '{method}'.");
            }
        }

        private static async Task<(string Text, bool IsError)> InvokeToolAsync(
            string toolName,
            JsonElement args,
            string userId,
            bool isAdmin,
            bool isVeterinarian,
            bool isStaff,
            IAppointmentService appointmentService,
            IVaccinationService vaccinationService,
            IVeterinarianService veterinarianService)
        {
            switch (toolName)
            {
                case "hizmetleri_listele":
                {
                    var services = await veterinarianService.GetActiveServicesAsync();
                    return (JsonSerializer.Serialize(services, JsonOptions), false);
                }

                case "evcil_hayvanlarim":
                {
                    var pets = await veterinarianService.GetPetsForUserAsync(userId, isStaff);
                    return (JsonSerializer.Serialize(pets, JsonOptions), false);
                }

                case "uygun_saatler":
                {
                    if (!TryGetInt(args, "hizmetId", out var hizmetId) || hizmetId <= 0)
                        return ("Geçerli bir 'hizmetId' tamsayı değeri giriniz.", true);

                    if (!TryGetString(args, "tarih", out var tarihStr) ||
                        !DateTime.TryParseExact(tarihStr, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var tarih))
                    {
                        return ("'tarih' parametresi 'yyyy-MM-dd' formatında olmalıdır (Örn: 2026-12-20).", true);
                    }

                    var result = await appointmentService.GetAvailableSlotsAsync(hizmetId, tarih);
                    if (!result.Success)
                        return (result.ErrorMessage ?? "Uygun saatler sorgulanamadı.", true);

                    if (!result.Data!.Any())
                        return ($"{tarih:yyyy-MM-dd} tarihinde seçilen hizmet için uygun hekim veya boş saat bulunamadı.", false);

                    return (JsonSerializer.Serialize(result.Data, JsonOptions), false);
                }

                case "asi_takvimi":
                {
                    if (!TryGetString(args, "hayvanAdi", out var hayvanAdi) || string.IsNullOrWhiteSpace(hayvanAdi))
                        return ("'hayvanAdi' parametresi zorunludur.", true);

                    var result = await vaccinationService.GetScheduleByPetNameAsync(hayvanAdi, userId, isAdmin, isVeterinarian);
                    if (!result.Success)
                        return (result.ErrorMessage ?? "Aşı takvimi bulunamadı.", true);

                    return (JsonSerializer.Serialize(result.Data, JsonOptions), false);
                }

                case "randevu_olustur":
                {
                    if (!TryGetInt(args, "evcilHayvanId", out var petId) || petId <= 0)
                        return ("Geçerli bir 'evcilHayvanId' giriniz.", true);

                    if (!TryGetInt(args, "hizmetId", out var serviceId) || serviceId <= 0)
                        return ("Geçerli bir 'hizmetId' giriniz.", true);

                    if (!TryGetInt(args, "veterinerId", out var vetId) || vetId <= 0)
                        return ("Geçerli bir 'veterinerId' giriniz.", true);

                    if (!TryGetString(args, "tarihSaat", out var dateTimeStr) ||
                        !DateTime.TryParse(dateTimeStr, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var appointmentDate))
                    {
                        return ("'tarihSaat' parametresi 'yyyy-MM-dd HH:mm' veya ISO-8601 formatında olmalıdır (Örn: 2026-12-20 14:30).", true);
                    }

                    TryGetString(args, "notlar", out var notes);

                    var request = new CreateAppointmentRequestDto
                    {
                        PetId = petId,
                        ServiceId = serviceId,
                        VeterinarianId = vetId,
                        AppointmentDate = appointmentDate,
                        Notes = notes
                    };

                    var result = await appointmentService.CreateAppointmentAsync(request, userId, isAdmin);
                    if (!result.Success)
                    {
                        return ($"Randevu oluşturulamadı: {result.ErrorMessage}", true);
                    }

                    return (JsonSerializer.Serialize(new
                    {
                        mesaj = "Randevu 'Bekliyor' durumunda başarıyla oluşturuldu.",
                        randevu = result.Data
                    }, JsonOptions), false);
                }

                default:
                    return ($"Bilinmeyen araç: '{toolName}'.", true);
            }
        }

        private static object[] GetToolDefinitions() => new object[]
        {
            new
            {
                name = "hizmetleri_listele",
                description = "Klinikte sunulan aktif veteriner hizmetlerini (ID, ad, süre ve ücret) listeler.",
                inputSchema = new
                {
                    type = "object",
                    properties = new { },
                    required = Array.Empty<string>()
                }
            },
            new
            {
                name = "evcil_hayvanlarim",
                description = "Yalnızca oturum açmış kullanıcının kayıtlı evcil hayvanlarını (ID, ad, tür, ırk, kilo) listeler.",
                inputSchema = new
                {
                    type = "object",
                    properties = new { },
                    required = Array.Empty<string>()
                }
            },
            new
            {
                name = "uygun_saatler",
                description = "Belirli bir tarih ve hizmet için o gün boş olan veteriner hekimleri ve müsait saat aralıklarını listeler.",
                inputSchema = new
                {
                    type = "object",
                    properties = new
                    {
                        hizmetId = new { type = "integer", description = "Hizmetin kimlik numarası (hizmetleri_listele ile alınabilir)." },
                        tarih = new { type = "string", description = "Randevu tarihi (yyyy-MM-dd formatında, örn: 2026-12-20)." }
                    },
                    required = new[] { "hizmetId", "tarih" }
                }
            },
            new
            {
                name = "asi_takvimi",
                description = "Kullanıcıya ait bir evcil hayvanın geçmiş aşı kayıtlarını ve yaklaşan aşı tarihlerini döndürür.",
                inputSchema = new
                {
                    type = "object",
                    properties = new
                    {
                        hayvanAdi = new { type = "string", description = "Evcil hayvanın adı (Örn: Pamuk)." }
                    },
                    required = new[] { "hayvanAdi" }
                }
            },
            new
            {
                name = "randevu_olustur",
                description = "'Bekliyor' durumunda yeni bir veteriner randevusu oluşturur. Hekim müsaitliği veya randevu çakışması varsa nedenini açıklar.",
                inputSchema = new
                {
                    type = "object",
                    properties = new
                    {
                        evcilHayvanId = new { type = "integer", description = "Evcil hayvanın kimlik numarası." },
                        hizmetId = new { type = "integer", description = "Seçilen hizmetin kimlik numarası." },
                        veterinerId = new { type = "integer", description = "Seçilen veteriner hekimin kimlik numarası." },
                        tarihSaat = new { type = "string", description = "Randevu tarih ve saati (Örn: 2026-12-20 14:30)." },
                        notlar = new { type = "string", description = "İsteğe bağlı randevu notu." }
                    },
                    required = new[] { "evcilHayvanId", "hizmetId", "veterinerId", "tarihSaat" }
                }
            }
        };

        private static bool TryGetInt(JsonElement obj, string propertyName, out int value)
        {
            value = 0;
            if (obj.ValueKind != JsonValueKind.Object || !obj.TryGetProperty(propertyName, out var prop))
                return false;

            if (prop.ValueKind == JsonValueKind.Number && prop.TryGetInt32(out value))
                return true;

            if (prop.ValueKind == JsonValueKind.String && int.TryParse(prop.GetString(), out value))
                return true;

            return false;
        }

        private static bool TryGetString(JsonElement obj, string propertyName, out string value)
        {
            value = string.Empty;
            if (obj.ValueKind != JsonValueKind.Object || !obj.TryGetProperty(propertyName, out var prop))
                return false;

            if (prop.ValueKind == JsonValueKind.String)
            {
                value = prop.GetString() ?? string.Empty;
                return true;
            }

            return false;
        }

        private static IResult JsonRpcSuccess(JsonElement? id, object result)
        {
            return Results.Json(new
            {
                jsonrpc = "2.0",
                id,
                result
            }, JsonOptions);
        }

        private static IResult JsonRpcError(JsonElement? id, int code, string message)
        {
            return Results.Json(new
            {
                jsonrpc = "2.0",
                id,
                error = new { code, message }
            }, JsonOptions);
        }
    }
}

