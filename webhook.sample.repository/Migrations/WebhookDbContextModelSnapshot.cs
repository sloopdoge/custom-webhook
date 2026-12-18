using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace webhook.sample.repository.Migrations;

[DbContext(typeof(WebhookDbContext))]
public class WebhookDbContextModelSnapshot : ModelSnapshot
{
    protected override void BuildModel(ModelBuilder modelBuilder)
        => BuildWebhookModel(modelBuilder);

    internal static void BuildWebhookModel(ModelBuilder modelBuilder)
    {
        modelBuilder.HasAnnotation("ProductVersion", "10.0.12");
        modelBuilder.Entity("webhook.sample.repository.WebhookDefinition", entity =>
        {
            entity.Property<Guid>("Id").ValueGeneratedOnAdd().HasColumnType("TEXT");
            entity.Property<string>("Name").IsRequired().HasColumnType("TEXT");
            entity.Property<string>("Path").IsRequired().HasColumnType("TEXT");
            entity.Property<string>("HttpMethod").IsRequired().HasColumnType("TEXT");
            entity.Property<bool>("IsEnabled").HasColumnType("INTEGER");
            entity.Property<string>("RequestSchemaJson").IsRequired().HasColumnType("TEXT");
            entity.Property<string>("RequestFieldRulesJson").IsRequired().HasColumnType("TEXT").HasDefaultValue("[]");
            entity.Property<string>("ResponseSchemaJson").IsRequired().HasColumnType("TEXT");
            entity.Property<string>("ResponseBodyJson").IsRequired().HasColumnType("TEXT");
            entity.Property<string>("ResponseBindingsJson").IsRequired().HasColumnType("TEXT").HasDefaultValue("[]");
            entity.Property<int>("ResponseStatusCode").HasColumnType("INTEGER");
            entity.Property<string>("AuthenticationType").IsRequired().HasColumnType("TEXT")
                .HasDefaultValue("None");
            entity.Property<string>("BearerToken").HasColumnType("TEXT");
            entity.HasKey("Id");
            entity.HasIndex("Path", "HttpMethod").IsUnique();
            entity.ToTable("webhooks");
        });
    }
}