using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace webhook.sample.repository.Migrations;

[DbContext(typeof(WebhookDbContext))]
[Migration("20261008000100_AddRequestFieldRules")]
public class AddRequestFieldRules : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.AddColumn<string>(
        name: "RequestFieldRulesJson", table: "webhooks", type: "TEXT", nullable: false, defaultValue: "[]");

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropColumn(name: "RequestFieldRulesJson", table: "webhooks");

    protected override void BuildTargetModel(ModelBuilder modelBuilder) =>
        WebhookDbContextModelSnapshot.BuildWebhookModel(modelBuilder);
}
