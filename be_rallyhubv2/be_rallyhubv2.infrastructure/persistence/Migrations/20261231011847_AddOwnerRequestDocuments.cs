using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace be_rallyhubv2.infrastructure.persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOwnerRequestDocuments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "owner_request_documents",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    storage_key = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    quota_started_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    owner_request_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_owner_request_documents", x => x.id);
                    table.ForeignKey(
                        name: "fk_owner_request_documents_owner_requests_owner_request_id",
                        column: x => x.owner_request_id,
                        principalTable: "owner_requests",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_owner_request_documents_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_owner_request_documents_owner_request_id",
                table: "owner_request_documents",
                column: "owner_request_id");

            migrationBuilder.CreateIndex(
                name: "ix_owner_request_documents_user_quota",
                table: "owner_request_documents",
                columns: new[] { "user_id", "quota_started_at" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "owner_request_documents");
        }
    }
}
