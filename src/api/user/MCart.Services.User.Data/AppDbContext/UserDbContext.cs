using MCart.Services.User.Data.Entity;
using MCart.Services.User.Shared.Enums;

using Microsoft.EntityFrameworkCore;

namespace MCart.Services.User.Data.AppDbContext
{
    public class UserDbContext : DbContext
    {
        #region Private variables

        #endregion

        #region Public variables
        public virtual DbSet<ApplicationUser> Users { get; set; }
        public virtual DbSet<UserRoleMapping> Roles { get; set; }
        public virtual DbSet<UserIdentity> Identities { get; set; }
        public virtual DbSet<UserSession> Sessions { get; set; }
        public virtual DbSet<UserAddress> Addresses { get; set; }
        #endregion

        #region Constructor
        public UserDbContext(DbContextOptions<UserDbContext> options)
            : base(options)
        {
            
        }
        #endregion

        #region Protected methods
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            #region users
            modelBuilder.Entity<ApplicationUser>(entity =>
            {
                entity.ToTable("users");
                entity.HasKey(e => e.Id)
                      .HasName("users_pkey");
                entity.Property(e => e.Id)
                      .HasColumnName("id");
                entity.Property(e => e.Email)
                      .HasColumnType("character varying")
                      .HasColumnName("email");
                entity.Property(e => e.PasswordHash)
                      .HasColumnName("password_hash");
                entity.Property(e => e.FirstName)
                      .HasColumnType("character varying(" + (int)LengthValidation.Fifty + ")")
                      .HasMaxLength((int)LengthValidation.Fifty)
                      .HasColumnName("first_name");
                entity.Property(e => e.LastName)
                      .HasColumnType("character varying(" + (int)LengthValidation.Fifty + ")")
                      .HasMaxLength((int)LengthValidation.Fifty)
                      .HasColumnName("last_name");
                entity.Property(e => e.PhoneNumber)
                      .HasColumnType("character varying(" + (int)LengthValidation.Twenty + ")")
                      .HasMaxLength((int)LengthValidation.Twenty)
                      .HasColumnName("phone_number");
                entity.Property(e => e.Gender)
                      .HasConversion<string>()
                      .HasColumnName("gender");
                entity.Property(e => e.Status)
                      .HasConversion<string>()
                      .HasColumnName("user_status");
                entity.Property(e => e.IsVerified)
                      .HasColumnName("is_verified");
                entity.Property(e => e.CreatedAt)
                      .HasColumnType("timestamp with time zone")
                      .HasColumnName("created_at");
                entity.Property(e => e.TokenValidAfter)
                      .HasColumnType("timestamp with time zone")
                      .HasColumnName("token_valid_after");
            });
            #endregion

            #region user_addresses
            modelBuilder.Entity<UserAddress>(entity =>
            {
                entity.ToTable("user_addresses");
                entity.HasKey(e => e.Id)
                      .HasName("user_addresses_pkey");
                entity.Property(e => e.Id)
                      .HasColumnName("id");
                entity.Property(e => e.UserId)
                      .HasColumnName("user_id");
                entity.Property(e => e.AddressLabel)
                      .HasConversion<string>()
                      .HasColumnName("address_label");
                entity.Property(e => e.AddressLine1)
                      .HasColumnType("character varying(" + (int)LengthValidation.TwoHundredFiftyFive + ")")
                      .HasMaxLength((int)LengthValidation.TwoHundredFiftyFive)
                      .HasColumnName("address_line1");
                entity.Property(e => e.AddressLine2)
                      .HasColumnType("character varying(" + (int)LengthValidation.TwoHundredFiftyFive + ")")
                      .HasMaxLength((int)LengthValidation.TwoHundredFiftyFive)
                      .HasColumnName("address_line2");
                entity.Property(e => e.City)
                      .HasColumnType("character varying(" + (int)LengthValidation.Hundred + ")")
                      .HasMaxLength((int)LengthValidation.Hundred)
                      .HasColumnName("city");
                entity.Property(e => e.State)
                      .HasColumnType("character varying(" + (int)LengthValidation.Hundred + ")")
                      .HasMaxLength((int)LengthValidation.Hundred)
                      .HasColumnName("state");
                entity.Property(e => e.PostalCode)
                      .HasColumnType("character varying(" + (int)LengthValidation.Twenty + ")")
                      .HasMaxLength((int)LengthValidation.Twenty)
                      .HasColumnName("postal_code");
                entity.Property(e => e.Country)
                      .HasColumnType("character varying(" + (int)LengthValidation.Hundred + ")")
                      .HasMaxLength((int)LengthValidation.Hundred)
                      .HasColumnName("country");
                entity.Property(e => e.IsDefault)
                      .HasColumnName("is_default");
                entity.HasOne(d => d.User)
                      .WithMany(p => p.Addresses)
                      .HasForeignKey(d => d.UserId)
                      .OnDelete(DeleteBehavior.Cascade)
                      .HasConstraintName("user_addresses_user_id_fkey");

            });
            #endregion

            #region user_identities
            modelBuilder.Entity<UserIdentity>(entity =>
            {
                entity.ToTable("user_identities");
                entity.HasKey(e => e.Id)
                      .HasName("user_identities_pkey");
                entity.Property(e => e.Id)
                      .HasColumnName("id");
                entity.Property(e => e.UserId)
                      .HasColumnName("user_id");
                entity.Property(e => e.AuthProvider)
                      .HasConversion<string>()
                      .HasColumnName("auth_provider");
                entity.Property(e => e.AuthProviderId)
                      .HasColumnType("character varying(" + (int)LengthValidation.TwoHundredFiftyFive + ")")
                      .HasMaxLength((int)LengthValidation.TwoHundredFiftyFive)
                      .HasColumnName("auth_provider_id");
                entity.Property(e => e.CreatedAt)
                      .HasColumnType("timestamp with time zone")
                      .HasColumnName("created_at");
                entity.HasOne(d => d.User)
                      .WithMany(p => p.Identities)
                      .HasForeignKey(d => d.UserId)
                      .OnDelete(DeleteBehavior.Cascade)
                      .HasConstraintName("user_identities_user_id_fkey");

                entity.HasIndex(e => new { e.AuthProvider, e.AuthProviderId })
                      .IsUnique(true)
                      .HasDatabaseName("user_identities_auth_provider_uq");
            });
            #endregion

            #region user_preferences
            modelBuilder.Entity<UserPreference>(entity =>
            {
                entity.ToTable("user_preferences");
                entity.HasKey(e => e.UserId)
                      .HasName("user_preferences_pkey");
                entity.Property(e => e.UserId)
                      .HasColumnName("user_id");
                entity.Property(e => e.MarketingEmail)
                      .HasColumnName("marketing_email");
                entity.Property(e => e.TransactionalSms)
                      .HasColumnName("transactional_sms");
                entity.Property(e => e.PushNotification)
                      .HasColumnName("push_notification");
                entity.Property(e => e.UpdatedAt)
                      .HasColumnType("timestamp with time zone")
                      .HasColumnName("updated_at");
                entity.HasOne(d => d.User)
                      .WithOne(p => p.UserPreference)
                      .HasForeignKey<UserPreference>(d => d.UserId)
                      .OnDelete(DeleteBehavior.Cascade)
                      .HasConstraintName("user_preference_user_id_fkey");
            });
            #endregion

            #region user_roles
            modelBuilder.Entity<UserRoleMapping>(entity =>
            {
                entity.ToTable("user_roles");
                entity.HasKey(e => e.UserId)
                      .HasName("user_roles_pkey");
                entity.Property(e => e.UserId)
                      .HasColumnName("user_id");
                entity.Property(e => e.ApplicationRole)
                      .HasConversion<string>()
                      .HasColumnName("role");
                entity.HasOne(d => d.User)
                      .WithMany(p => p.Roles)
                      .HasForeignKey(d => d.UserId)
                      .OnDelete(DeleteBehavior.Cascade)
                      .HasConstraintName("user_roles_user_id_fkey");

                entity.HasIndex(e => new { e.UserId, e.ApplicationRole })
                      .IsUnique(true)
                      .HasDatabaseName("user_roles_uq");
            });
            #endregion

            #region user_sessions
            modelBuilder.Entity<UserSession>(entity =>
            {
                entity.ToTable("user_sessions");
                entity.HasKey(e => e.Id)
                      .HasName("user_sessions_pkey");
                entity.Property(e => e.Id)
                      .HasColumnName("id");
                entity.Property(e => e.UserId)
                      .HasColumnName("user_id");
                entity.Property(e => e.RefreshTokenHash)
                      .HasColumnType("character varying(" + (int)LengthValidation.TwoHundredFiftyFive + ")")
                      .HasMaxLength((int)LengthValidation.TwoHundredFiftyFive)
                      .HasColumnName("refresh_token_hash");
                entity.Property(e => e.DeviceInfo)
                      .HasColumnType("character varying(" + (int)LengthValidation.TwoHundredFiftyFive + ")")
                      .HasMaxLength((int)LengthValidation.TwoHundredFiftyFive)
                      .HasColumnName("device_info");
                entity.Property(e => e.IsPersistent)
                      .HasColumnName("is_persistent");
                entity.Property(e => e.CreatedAt)
                      .HasColumnType("timestamp with time zone")
                      .HasColumnName("created_at");
                entity.Property(e => e.ExpiresAt)
                      .HasColumnType("timestamp with time zone")
                      .HasColumnName("expires_at");
                entity.HasOne(d => d.User)
                      .WithMany(p => p.Sessions)
                      .HasForeignKey(d => d.UserId)
                      .OnDelete(DeleteBehavior.Cascade)
                      .HasConstraintName("user_sessions_user_id_fkey");
            });
            #endregion
        }
        #endregion
    }
}
