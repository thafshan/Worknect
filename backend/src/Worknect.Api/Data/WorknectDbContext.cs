using Microsoft.EntityFrameworkCore;
using Worknect.Api.Modules.Identity.Entities;

namespace Worknect.Api.Data;

public class WorknectDbContext : DbContext
{
    public WorknectDbContext(
        DbContextOptions<WorknectDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<UserCredential> UserCredentials => Set<UserCredential>();
    public DbSet<UserSession> UserSessions => Set<UserSession>();
    public DbSet<EmailVerificationToken> EmailVerificationTokens =>
        Set<EmailVerificationToken>();
    public DbSet<PasswordResetToken> PasswordResetTokens =>
        Set<PasswordResetToken>();
    public DbSet<AccountContext> AccountContexts =>
        Set<AccountContext>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(WorknectDbContext).Assembly
        );
    }
}