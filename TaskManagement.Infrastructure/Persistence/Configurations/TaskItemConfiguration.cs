using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskManagement.Domain.Entities;
using TaskManagement.Infrastructure.Identity;

namespace TaskManagement.Infrastructure.Persistence.Configurations;

public class TaskItemConfiguration : IEntityTypeConfiguration<TaskItem>
{
    public void Configure(EntityTypeBuilder<TaskItem> builder)
    {
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).ValueGeneratedNever();

        builder.Property(t => t.Title).HasMaxLength(200).IsRequired();

        builder.Property(t => t.Description).HasMaxLength(1000).IsRequired(false);

        builder.Property(t => t.DueDate).IsRequired();

        // 1 taskitem belong to 1 project and project has many taskitems.
        builder.HasOne<Project>()
       .WithMany()
       .HasForeignKey(t => t.ProjectId)
       .IsRequired()
       .OnDelete(DeleteBehavior.Cascade);

        // AssignedToUserId is a foreign key that points to the aspnetusers.
       builder.HasOne<ApplicationUser>()
       .WithMany()
       .HasForeignKey(t => t.AssignedToUserId)
       .IsRequired(false)
       .OnDelete(DeleteBehavior.Restrict);
    }
}
