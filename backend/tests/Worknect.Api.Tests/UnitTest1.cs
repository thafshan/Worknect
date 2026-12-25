using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore;
using Worknect.Api.Data;
using Worknect.Api.Modules.Identity.Entities;

namespace Worknect.Api.Tests;

public class IdentityModelTests : IDisposable
{
    private readonly WorknectDbContext _context;

    public IdentityModelTests()
    {
        var options = new DbContextOptionsBuilder<WorknectDbContext>()
            .UseNpgsql(
                "Host=localhost;Database=worknect_model_test;" +
                "Username=model_test;Password=not-used"
            )
            .Options;

        _context = new WorknectDbContext(options);
    }

    private IEntityType Entity<TEntity>() where TEntity : class
    {
        return _context.Model.FindEntityType(typeof(TEntity))
            ?? throw new InvalidOperationException(
                $"Entity {typeof(TEntity).Name} was not found."
            );
    }

    private string ColumnName<TEntity>(string propertyName)
        where TEntity : class
    {
        var entity = Entity<TEntity>();

        var tableName = entity.GetTableName()
            ?? throw new InvalidOperationException("Table name missing.");

        var table = StoreObjectIdentifier.Table(
            tableName,
            entity.GetSchema()
        );

        return entity.FindProperty(propertyName)?.GetColumnName(table)
            ?? throw new InvalidOperationException(
                $"Column for {propertyName} was not found."
            );
    }

    [Fact]
    public void IdentityEntities_MapToExpectedTables()
    {
        Assert.Equal("users", Entity<User>().GetTableName());
        Assert.Equal("user_credentials", Entity<UserCredential>().GetTableName());
        Assert.Equal("user_sessions", Entity<UserSession>().GetTableName());
        Assert.Equal(
            "email_verification_tokens",
            Entity<EmailVerificationToken>().GetTableName()
        );
        Assert.Equal(
            "password_reset_tokens",
            Entity<PasswordResetToken>().GetTableName()
        );
        Assert.Equal(
            "account_contexts",
            Entity<AccountContext>().GetTableName()
        );
    }

    [Fact]
    public void User_MapsExpectedColumnsAndTypes()
    {
        var entity = Entity<User>();

        Assert.Equal("normalized_email",
            ColumnName<User>(nameof(User.NormalizedEmail)));

        Assert.Equal("email_verified_at",
            ColumnName<User>(nameof(User.EmailVerifiedAt)));

        Assert.Equal("is_suspended",
            ColumnName<User>(nameof(User.IsSuspended)));

        Assert.Equal("deleted_at",
            ColumnName<User>(nameof(User.DeletedAt)));

        Assert.Equal(
            "character varying(320)",
            entity.FindProperty(nameof(User.Email))!.GetColumnType()
        );

        Assert.Equal(
            "timestamp with time zone",
            entity.FindProperty(nameof(User.EmailVerifiedAt))!.GetColumnType()
        );
    }

    [Fact]
    public void Session_UsesPostgreSqlInetForIpAddress()
    {
        var entity = Entity<UserSession>();

        Assert.Equal(
            "inet",
            entity.FindProperty(nameof(UserSession.IpAddress))!.GetColumnType()
        );
    }

    [Fact]
    public void IdentityEntities_HaveExpectedUniqueIndexes()
    {
        AssertUniqueIndex<User>(
            "uq_users_normalized_email"
        );

        AssertUniqueIndex<UserCredential>(
            "uq_user_credentials_user_id"
        );

        AssertUniqueIndex<UserSession>(
            "uq_user_sessions_session_token_hash"
        );

        AssertUniqueIndex<EmailVerificationToken>(
            "uq_email_verification_tokens_token_hash"
        );

        AssertUniqueIndex<PasswordResetToken>(
            "uq_password_reset_tokens_token_hash"
        );

        AssertUniqueIndex<AccountContext>(
            "uq_account_contexts_user_id_account_type"
        );
    }

    [Fact]
    public void UserSession_HasUserAndExpiryIndex()
    {
        var indexes = Entity<UserSession>().GetIndexes();

        Assert.Contains(indexes, index =>
            index.GetDatabaseName() ==
            "ix_user_sessions_user_id_expires_at"
            && index.Properties.Select(p => p.Name).SequenceEqual(
                new[]
                {
                    nameof(UserSession.UserId),
                    nameof(UserSession.ExpiresAt)
                }
            )
        );
    }

    [Fact]
    public void Credential_HasUniqueOneToOneUserRelationship()
    {
        var foreignKey = Entity<UserCredential>()
            .GetForeignKeys()
            .Single();

        Assert.True(foreignKey.IsUnique);
        Assert.Equal(DeleteBehavior.Restrict, foreignKey.DeleteBehavior);
        Assert.Equal(typeof(User), foreignKey.PrincipalEntityType.ClrType);
    }

    [Fact]
    public void IdentityRelatedEntities_RestrictUserDeletion()
    {
        var entityTypes = new[]
        {
            typeof(UserSession),
            typeof(EmailVerificationToken),
            typeof(PasswordResetToken),
            typeof(AccountContext)
        };

        foreach (var type in entityTypes)
        {
            var entity = _context.Model.FindEntityType(type)!;
            var foreignKey = entity.GetForeignKeys().Single();

            Assert.Equal(
                DeleteBehavior.Restrict,
                foreignKey.DeleteBehavior
            );

            Assert.Equal(
                typeof(User),
                foreignKey.PrincipalEntityType.ClrType
            );
        }
    }

   [Fact]
public void AccountContext_HasSupportedAccountTypeConstraint()
{
    var designTimeModel =
        _context.GetService<IDesignTimeModel>().Model;

    var entity = designTimeModel.FindEntityType(
        typeof(AccountContext)
    )!;

    var constraint = entity
        .GetCheckConstraints()
        .Single();

    Assert.Equal(
        "ck_account_contexts_account_type",
        constraint.Name
    );

    Assert.Equal(
        "account_type IN ('Candidate', 'Referrer', 'Employer')",
        constraint.Sql
    );
}

    [Fact]
    public void BooleanDefaults_AreConfigured()
    {
        Assert.Equal(
            true,
            Entity<User>()
                .FindProperty(nameof(User.IsActive))!
                .GetDefaultValue()
        );

        Assert.Equal(
            false,
            Entity<User>()
                .FindProperty(nameof(User.IsSuspended))!
                .GetDefaultValue()
        );

        Assert.Equal(
            true,
            Entity<AccountContext>()
                .FindProperty(nameof(AccountContext.IsActive))!
                .GetDefaultValue()
        );
    }

    private void AssertUniqueIndex<TEntity>(string indexName)
        where TEntity : class
    {
        Assert.Contains(
            Entity<TEntity>().GetIndexes(),
            index => index.IsUnique &&
                     index.GetDatabaseName() == indexName
        );
    }

    public void Dispose()
    {
        _context.Dispose();
    }
}
