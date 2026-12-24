using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace FerroDesign.Web.Data;

/// <summary>The catalog, and the backoffice's user. Users only: there are no roles.</summary>
public sealed class SiteDbContext(DbContextOptions<SiteDbContext> options) : IdentityUserContext<IdentityUser>(options)
{
    public DbSet<CategoryEntity> Categories => Set<CategoryEntity>();
    public DbSet<CategoryTypeEntity> CategoryTypes => Set<CategoryTypeEntity>();
    public DbSet<ProductEntity> Products => Set<ProductEntity>();
    public DbSet<ProductPhotoEntity> ProductPhotos => Set<ProductPhotoEntity>();
    public DbSet<SpecificationEntity> Specifications => Set<SpecificationEntity>();
    public DbSet<OptionGroupEntity> OptionGroups => Set<OptionGroupEntity>();
    public DbSet<MaterialEntity> Materials => Set<MaterialEntity>();
    public DbSet<ProductMaterialEntity> ProductMaterials => Set<ProductMaterialEntity>();
    public DbSet<ProductSizeEntity> ProductSizes => Set<ProductSizeEntity>();
    public DbSet<SeedRecord> SeedRecords => Set<SeedRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<CategoryEntity>(category =>
        {
            category.HasIndex(c => c.Slug).IsUnique();
            category.ComplexProperty(c => c.Name);
            category.ComplexProperty(c => c.Intro);
            category.ComplexProperty(c => c.PhotoNote);
            category.HasMany(c => c.Types).WithOne().HasForeignKey(t => t.CategoryId).OnDelete(DeleteBehavior.Cascade);
            category.HasMany(c => c.Products).WithOne().HasForeignKey(p => p.CategoryId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CategoryTypeEntity>(type =>
        {
            type.HasIndex(t => new { t.CategoryId, t.Key }).IsUnique();
            type.ComplexProperty(t => t.Name);
        });

        modelBuilder.Entity<ProductEntity>(product =>
        {
            product.HasIndex(p => p.Slug).IsUnique();
            product.HasIndex(p => p.Code).IsUnique();
            product.ComplexProperty(p => p.Name);
            product.ComplexProperty(p => p.Summary);
            product.ComplexProperty(p => p.Description);
            product.Property(p => p.Price).HasPrecision(10, 0);
            product.Property(p => p.PriceMax).HasPrecision(10, 0);
            product.HasOne(p => p.Type).WithMany().HasForeignKey(p => p.CategoryTypeId).OnDelete(DeleteBehavior.Restrict);
            product.HasMany(p => p.Photos).WithOne().HasForeignKey(p => p.ProductId).OnDelete(DeleteBehavior.Cascade);
            product.HasMany(p => p.Specifications).WithOne().HasForeignKey(s => s.ProductId).OnDelete(DeleteBehavior.Cascade);
            product.HasMany(p => p.Materials).WithOne().HasForeignKey(m => m.ProductId).OnDelete(DeleteBehavior.Cascade);
            product.HasMany(p => p.Sizes).WithOne().HasForeignKey(s => s.ProductId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SpecificationEntity>(specification =>
        {
            specification.ComplexProperty(s => s.Label);
            specification.ComplexProperty(s => s.Value);
        });

        modelBuilder.Entity<OptionGroupEntity>(group =>
        {
            group.ComplexProperty(g => g.Name);
            group.HasMany(g => g.Materials).WithOne(m => m.Group).HasForeignKey(m => m.OptionGroupId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<MaterialEntity>().ComplexProperty(m => m.Name);

        modelBuilder.Entity<ProductMaterialEntity>(link =>
        {
            link.HasKey(l => new { l.ProductId, l.MaterialId });
            link.HasOne(l => l.Material).WithMany().HasForeignKey(l => l.MaterialId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<SeedRecord>().HasKey(s => s.Name);
    }
}
