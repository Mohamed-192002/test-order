using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Linq.Expressions;
using Templete.Core.Consts;
using Templete.Domain.Entities.Logges;
using Templete.Infrastructure.DataConfig.Interceptors;


namespace Templete.Infrastructure.DataConfig;

public class TempleteContext(DbContextOptions<TempleteContext> options, IServiceProvider serviceProvider, IHttpContextAccessor httpContextAccessor)
    : IdentityDbContext<
    User,
    Role,
    int,
    IdentityUserClaim<int>,
    UserRole,
    IdentityUserLogin<int>,
    IdentityRoleClaim<int>,
    IdentityUserToken<int>>(options)
{
    private readonly IServiceProvider _serviceProvider = serviceProvider;
    private readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.AddInterceptors(new OverRideSaveChangesInterceptor(_serviceProvider.GetRequiredService<IHttpContextAccessor>()));

        base.OnConfiguring(optionsBuilder);
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        #region Identity Configuration
        builder.Entity<Role>(entity =>
        {
            entity.ToTable("Roles");
        });

        builder.Entity<User>(entity =>
        {
            entity.ToTable("Users");
        });

        builder.Entity<UserRole>(entity =>
        {
            entity.ToTable("UserRoles");
            entity.HasKey(ur => new { ur.UserId, ur.RoleId });

            entity.HasOne(ur => ur.User)
                  .WithMany(u => u.UserRoles)
                  .HasForeignKey(ur => ur.UserId);

            entity.HasOne(ur => ur.Role)
                  .WithMany(r => r.UserRoles)
                  .HasForeignKey(ur => ur.RoleId);
        });

        builder.Entity<UserRole>()
            .HasQueryFilter(ur =>
                ur.Role.LastAction != LastActionName.Delete &&
                ur.User.LastAction != LastActionName.Delete);


        builder.Entity<IdentityUserClaim<int>>(entity =>
        {
            entity.ToTable("UserClaims");
        });

        builder.Entity<IdentityRoleClaim<int>>(entity =>
        {
            entity.ToTable("RoleClaims");
        });

        builder.Entity<IdentityUserLogin<int>>(entity =>
        {
            entity.ToTable("UserLogins");
        });

        builder.Entity<IdentityUserToken<int>>(entity =>
        {
            entity.ToTable("UserTokens");
        });
        #endregion

        #region Configuration for EntityBase
        builder.Model.GetEntityTypes()
          .Where(entityType => typeof(EntityBase).IsAssignableFrom(entityType.ClrType))
          .ToList()
          .ForEach(entityType =>
          {
              builder.Entity(entityType.ClrType)
                          .HasIndex(nameof(EntityBase.LastAction));

              builder.Entity(entityType.ClrType).HasQueryFilter(ConvertFilterExpression<EntityBase>(entityType.ClrType));
              builder.Entity(entityType.ClrType)
                .HasOne("CreatedBy")
                .WithMany()
                .HasForeignKey("CreatedUserId")
                .OnDelete(DeleteBehavior.Restrict);

              builder.Entity(entityType.ClrType)
                  .HasOne("ModifiedUser")
                  .WithMany()
                  .HasForeignKey("ModifiedUserId")
                  .OnDelete(DeleteBehavior.Restrict);
          });
        builder.Entity<User>().HasQueryFilter(u => u.LastAction != LastActionName.Delete);
        builder.Entity<Role>().HasQueryFilter(u => u.LastAction != LastActionName.Delete);
        #endregion

        #region Confegration
       
        builder.Entity<User>()
            .Ignore(x => x.ModifiedUser);

        builder.Entity<User>()
            .Ignore(x => x.CreatedBy);

        #endregion

        #region Precision Configuration
       
        #endregion

    }
    private LambdaExpression ConvertFilterExpression<TInterface>(Type type) where TInterface : EntityBase
    {
        var parameter = Expression.Parameter(type, "e");
        var property = Expression.Property(parameter, nameof(EntityBase.LastAction));
        var deletedValue = Expression.Constant(LastActionName.Delete); // assuming LastActionName.Delete is a string constant "D"
        var notDeleted = Expression.NotEqual(property, deletedValue);
        var lambda = Expression.Lambda(notDeleted, parameter);
        return lambda;
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var entries = ChangeTracker.Entries<EntityBase>();

        foreach (var entityEntry in entries)
        {
            var currentUserId = _httpContextAccessor.HttpContext?.User.GetUserId()! ?? 1;

            if (entityEntry.State == EntityState.Added)
            {
                entityEntry.Property(x => x.CreatedUserId).CurrentValue = currentUserId;
                entityEntry.Property(x => x.CreateDate).CurrentValue = DateTime.Now;

            }
            else if (entityEntry.State == EntityState.Modified)
            {
                entityEntry.Property(x => x.ModifiedUserId).CurrentValue = currentUserId;
                entityEntry.Property(x => x.ModifiedDate).CurrentValue = DateTime.Now;
            }
            else if (entityEntry.State == EntityState.Deleted)
            {
                entityEntry.Property(x => x.ModifiedUserId).CurrentValue = currentUserId;
                entityEntry.Property(x => x.ModifiedDate).CurrentValue = DateTime.Now;
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }


    public DbSet<ExcptionLog> ExcptionLogs { get; set; }
    public DbSet<RequestLog> RequestLogs { get; set; }
    public DbSet<Order> Orders { get; set; }
    public DbSet<OrderItem> OrderItems { get; set; }

}
