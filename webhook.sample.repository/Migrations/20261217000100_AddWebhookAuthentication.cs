using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace webhook.sample.repository.Migrations;

[DbContext(typeof(WebhookDbContext))]
[Migration("20261217000100_AddWebhookAuthentication")]
public class AddWebhookAuthentication : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "AuthenticationType", table: "webhooks", type: "TEXT", nullable: false, defaultValue: "None");
        migrationBuilder.AddColumn<string>(name: "BearerToken", table: "webhooks", type: "TEXT", nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "BearerToken", table: "webhooks");
        migrationBuilder.DropColumn(name: "AuthenticationType", table: "webhooks");
    }

    protected override void BuildTargetModel(ModelBuilder modelBuilder) =>
        WebhookDbContextModelSnapshot.BuildWebhookModel(modelBuilder);
}
