using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskManagement.Domain.Entities;

namespace TaskManagement.Infrastructure.Persistence.Configurations;

public class ProjectConfiguration : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> builder)
    {
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Name).IsRequired().HasMaxLength(100);
        builder.Property(p => p.Description).HasMaxLength(500);
        builder.Property(p => p.CreatedAt).IsRequired();
        builder.Property(p => p.OwnerId).IsRequired();

        builder.HasMany(p => p.Tasks)
               .WithOne()
               .HasForeignKey(t => t.ProjectId)
               .IsRequired(false)
               .OnDelete(DeleteBehavior.SetNull);

        builder.Navigation(p => p.Tasks)
               .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
