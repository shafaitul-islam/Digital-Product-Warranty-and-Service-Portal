using DWS.Entities.Enums;
using DWS.Entities.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DWS.DataAccess.Configurations;

/// <summary>
/// Configures payment storage and its relationships.
/// </summary>
public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("Payments");
        builder.HasKey(payment => payment.PaymentId);

        builder.Property(payment => payment.Amount)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(payment => payment.Currency)
            .HasMaxLength(3)
            .IsRequired();

        builder.Property(payment => payment.TransactionId)
            .HasMaxLength(30)
            .IsRequired();

        builder.HasIndex(payment => payment.TransactionId)
            .IsUnique();

        builder.Property(payment => payment.SessionKey)
            .HasMaxLength(100);

        builder.Property(payment => payment.GatewayPageUrl)
            .HasMaxLength(500);

        builder.Property(payment => payment.ValidationId)
            .HasMaxLength(100);

        builder.Property(payment => payment.BankTransactionId)
            .HasMaxLength(100);

        builder.Property(payment => payment.CardType)
            .HasMaxLength(100);

        builder.Property(payment => payment.GatewayStatus)
            .HasMaxLength(30);

        builder.Property(payment => payment.Status)
            .HasDefaultValue(PaymentStatus.Pending)
            .HasSentinel((PaymentStatus)0)
            .IsRequired();

        builder.Property(payment => payment.CreatedAt)
            .HasColumnType("datetime2")
            .IsRequired();

        builder.Property(payment => payment.PaidAt)
            .HasColumnType("datetime2");

        builder.HasOne(payment => payment.ServiceRequest)
            .WithMany(request => request.Payments)
            .HasForeignKey(payment => payment.ServiceRequestId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(payment => payment.Customer)
            .WithMany()
            .HasForeignKey(payment => payment.CustomerId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasIndex(payment => payment.ServiceRequestId);
        // Only one payment attempt may remain pending for a service request at a time.
        builder.HasIndex(payment => payment.ServiceRequestId)
            .IsUnique()
            .HasDatabaseName("IX_Payments_ServiceRequestId_Pending")
            .HasFilter("[Status] = 1");
        builder.HasIndex(payment => payment.CustomerId);
    }
}
