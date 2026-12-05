using GloboTicket.Domain.Entities;
using GloboTicket.Infrastructure.Persistence.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using System;
using System.Collections.Generic;
using System.Text;

namespace GloboTicket.Infrastructure.Persistence
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {

        }
        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);
            builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
            if (Database.ProviderName == "Npgsql.EntityFrameworkCore.PostgreSQL")
            {
                builder.Entity<EmailOutboxMessage>()
                    .Property(message => message.Version)
                    .HasColumnName("xmin")
                    .HasColumnType("xid")
                    .IsRowVersion();
            }
            else
            {
                builder.Entity<EmailOutboxMessage>().Ignore(message => message.Version);
                if (Database.ProviderName == "Microsoft.EntityFrameworkCore.Sqlite")
                {
                    var utcTicks = new ValueConverter<DateTimeOffset, long>(
                        value => value.UtcTicks,
                        value => new DateTimeOffset(value, TimeSpan.Zero));
                    builder.Entity<EmailOutboxMessage>().Property(message => message.CreatedAt).HasConversion(utcTicks);
                    builder.Entity<EmailOutboxMessage>().Property(message => message.NextAttemptAt).HasConversion(utcTicks);
                    builder.Entity<EmailOutboxMessage>().Property(message => message.LeaseExpiresAt).HasConversion(utcTicks);
                    builder.Entity<EmailOutboxMessage>().Property(message => message.SentAt).HasConversion(utcTicks);
                }
            }
        }
        public virtual DbSet<Event> Events => Set<Event>();
        public virtual DbSet<TicketType> TicketTypes => Set<TicketType>();
        public virtual DbSet<TicketPricingTiers> TicketPricingTiers => Set<TicketPricingTiers>();
        public virtual DbSet<Ticket> Tickets =>Set<Ticket>();
        public virtual DbSet<Tenant> Tenants => Set<Tenant>();
        public virtual DbSet<EventCategory> EventCategories => Set<EventCategory>();
        public virtual DbSet<PhoneNumbers> PhoneNumbers => Set<PhoneNumbers>();
        public virtual DbSet<SuspensionLog>SuspensionLogs { get; set; }
        public virtual DbSet<RefreshToken> RefreshTokens { get; set; }
        public virtual DbSet<EmailOutboxMessage> EmailOutboxMessages => Set<EmailOutboxMessage>();

    }
}
