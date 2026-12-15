using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiMVC.Models;

namespace VeterinerKlinigiMVC.Data
{
    public class ApplicationDbContext
        : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Clinic> Clinics { get; set; }

        public DbSet<Pet> Pets { get; set; }

        public DbSet<Service> Services { get; set; }

        public DbSet<Veterinarian> Veterinarians { get; set; }

        public DbSet<VeterinarianService> VeterinarianServices { get; set; }

        public DbSet<VeterinarianAvailability> VeterinarianAvailabilities { get; set; }

        public DbSet<Vaccination> Vaccinations { get; set; }

        public DbSet<Appointment> Appointments { get; set; }

        protected override void OnModelCreating(
            ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // ApplicationUser MCP API Key unique index (when not null)
            builder.Entity<ApplicationUser>()
                .HasIndex(u => u.McpApiKey)
                .IsUnique()
                .HasFilter("[McpApiKey] IS NOT NULL");

            // Pet -> Owner
            builder.Entity<Pet>()
                .HasOne(p => p.Owner)
                .WithMany(u => u.Pets)
                .HasForeignKey(p => p.OwnerId)
                .OnDelete(DeleteBehavior.Cascade);

            // VeterinarianService (Many-to-Many)
            builder.Entity<VeterinarianService>()
                .HasKey(vs => new { vs.VeterinarianId, vs.ServiceId });

            builder.Entity<VeterinarianService>()
                .HasOne(vs => vs.Veterinarian)
                .WithMany(v => v.VeterinarianServices)
                .HasForeignKey(vs => vs.VeterinarianId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<VeterinarianService>()
                .HasOne(vs => vs.Service)
                .WithMany(s => s.VeterinarianServices)
                .HasForeignKey(vs => vs.ServiceId)
                .OnDelete(DeleteBehavior.Cascade);

            // Veterinarian -> Clinic & User
            builder.Entity<Veterinarian>()
                .HasOne(v => v.Clinic)
                .WithMany(c => c.Veterinarians)
                .HasForeignKey(v => v.ClinicId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.Entity<Veterinarian>()
                .HasOne(v => v.User)
                .WithMany()
                .HasForeignKey(v => v.UserId)
                .OnDelete(DeleteBehavior.SetNull);

            // Service -> Clinic
            builder.Entity<Service>()
                .HasOne(s => s.Clinic)
                .WithMany(c => c.Services)
                .HasForeignKey(s => s.ClinicId)
                .OnDelete(DeleteBehavior.SetNull);

            // VeterinarianAvailability -> Veterinarian
            builder.Entity<VeterinarianAvailability>()
                .HasOne(a => a.Veterinarian)
                .WithMany(v => v.Availabilities)
                .HasForeignKey(a => a.VeterinarianId)
                .OnDelete(DeleteBehavior.Cascade);

            // Vaccination -> Pet & Veterinarian
            builder.Entity<Vaccination>()
                .HasOne(vac => vac.Pet)
                .WithMany(p => p.Vaccinations)
                .HasForeignKey(vac => vac.PetId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Vaccination>()
                .HasOne(vac => vac.Veterinarian)
                .WithMany()
                .HasForeignKey(vac => vac.VeterinarianId)
                .OnDelete(DeleteBehavior.SetNull);

            // Appointment -> Pet, Service, Veterinarian (Restrict to prevent SQL Server multiple cascade paths)
            builder.Entity<Appointment>()
                .HasOne(a => a.Pet)
                .WithMany(p => p.Appointments)
                .HasForeignKey(a => a.PetId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Appointment>()
                .HasOne(a => a.Service)
                .WithMany(s => s.Appointments)
                .HasForeignKey(a => a.ServiceId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Appointment>()
                .HasOne(a => a.Veterinarian)
                .WithMany(v => v.Appointments)
                .HasForeignKey(a => a.VeterinarianId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}