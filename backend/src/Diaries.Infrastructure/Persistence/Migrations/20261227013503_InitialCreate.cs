using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Diaries.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261227013503_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "audit_logs",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                patient_id = table.Column<Guid>(type: "uuid", nullable: false),
                actor_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                actor_role = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                action = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                entity_type = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                entity_id = table.Column<Guid>(type: "uuid", nullable: false),
                metadata_json = table.Column<string>(type: "text", nullable: true),
                ip_address = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_audit_logs", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "users",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                email = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                password_hash = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                full_name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                role = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                professional_license = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                is_active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_users", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "care_links",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                patient_id = table.Column<Guid>(type: "uuid", nullable: false),
                professional_id = table.Column<Guid>(type: "uuid", nullable: false),
                requested_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                requested_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                accepted_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                revoked_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_care_links", x => x.id);
                table.ForeignKey(
                    name: "FK_care_links_users_patient_id",
                    column: x => x.patient_id,
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_care_links_users_professional_id",
                    column: x => x.professional_id,
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "diaries",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                owner_id = table.Column<Guid>(type: "uuid", nullable: false),
                title = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                color_hex = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: true),
                is_locked = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                is_archived = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_diaries", x => x.id);
                table.ForeignKey(
                    name: "FK_diaries_users_owner_id",
                    column: x => x.owner_id,
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "diary_pages",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                diary_id = table.Column<Guid>(type: "uuid", nullable: false),
                page_number = table.Column<int>(type: "integer", nullable: false),
                title = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                mood_score = table.Column<int>(type: "integer", nullable: true),
                mood_tag = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                entry_date = table.Column<DateOnly>(type: "date", nullable: false),
                encrypted_content = table.Column<byte[]>(type: "bytea", nullable: false),
                content_nonce = table.Column<byte[]>(type: "bytea", nullable: false),
                content_tag = table.Column<byte[]>(type: "bytea", nullable: false),
                key_version = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_diary_pages", x => x.id);
                table.ForeignKey(
                    name: "FK_diary_pages_diaries_diary_id",
                    column: x => x.diary_id,
                    principalTable: "diaries",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "diary_shares",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                diary_id = table.Column<Guid>(type: "uuid", nullable: false),
                professional_id = table.Column<Guid>(type: "uuid", nullable: false),
                care_link_id = table.Column<Guid>(type: "uuid", nullable: false),
                granted_by_patient_id = table.Column<Guid>(type: "uuid", nullable: false),
                granted_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                revoked_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_diary_shares", x => x.id);
                table.ForeignKey(
                    name: "FK_diary_shares_care_links_care_link_id",
                    column: x => x.care_link_id,
                    principalTable: "care_links",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_diary_shares_diaries_diary_id",
                    column: x => x.diary_id,
                    principalTable: "diaries",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_diary_shares_users_professional_id",
                    column: x => x.professional_id,
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "clinical_annotations",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                diary_id = table.Column<Guid>(type: "uuid", nullable: false),
                diary_page_id = table.Column<Guid>(type: "uuid", nullable: true),
                professional_id = table.Column<Guid>(type: "uuid", nullable: false),
                is_visible_to_patient = table.Column<bool>(type: "boolean", nullable: false),
                encrypted_content = table.Column<byte[]>(type: "bytea", nullable: false),
                content_nonce = table.Column<byte[]>(type: "bytea", nullable: false),
                content_tag = table.Column<byte[]>(type: "bytea", nullable: false),
                key_version = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_clinical_annotations", x => x.id);
                table.ForeignKey(
                    name: "FK_clinical_annotations_diaries_diary_id",
                    column: x => x.diary_id,
                    principalTable: "diaries",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_clinical_annotations_diary_pages_diary_page_id",
                    column: x => x.diary_page_id,
                    principalTable: "diary_pages",
                    principalColumn: "id",
                    onDelete: ReferentialAction.SetNull);
                table.ForeignKey(
                    name: "FK_clinical_annotations_users_professional_id",
                    column: x => x.professional_id,
                    principalTable: "users",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "ix_audit_logs_patient_created_at",
            table: "audit_logs",
            columns: new[] { "patient_id", "created_at_utc" });

        migrationBuilder.CreateIndex(
            name: "ix_care_links_patient_professional_status",
            table: "care_links",
            columns: new[] { "patient_id", "professional_id", "status" });

        migrationBuilder.CreateIndex(
            name: "IX_care_links_professional_id",
            table: "care_links",
            column: "professional_id");

        migrationBuilder.CreateIndex(
            name: "IX_clinical_annotations_diary_page_id",
            table: "clinical_annotations",
            column: "diary_page_id");

        migrationBuilder.CreateIndex(
            name: "ix_clinical_annotations_diary_professional",
            table: "clinical_annotations",
            columns: new[] { "diary_id", "professional_id" });

        migrationBuilder.CreateIndex(
            name: "ix_clinical_annotations_diary_visibility",
            table: "clinical_annotations",
            columns: new[] { "diary_id", "is_visible_to_patient" });

        migrationBuilder.CreateIndex(
            name: "IX_clinical_annotations_professional_id",
            table: "clinical_annotations",
            column: "professional_id");

        migrationBuilder.CreateIndex(
            name: "ix_diaries_owner_archived",
            table: "diaries",
            columns: new[] { "owner_id", "is_archived" });

        migrationBuilder.CreateIndex(
            name: "ux_diary_pages_diary_page_number",
            table: "diary_pages",
            columns: new[] { "diary_id", "page_number" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_diary_shares_care_link_id",
            table: "diary_shares",
            column: "care_link_id");

        migrationBuilder.CreateIndex(
            name: "ix_diary_shares_diary_professional_revoked",
            table: "diary_shares",
            columns: new[] { "diary_id", "professional_id", "revoked_at_utc" });

        migrationBuilder.CreateIndex(
            name: "IX_diary_shares_professional_id",
            table: "diary_shares",
            column: "professional_id");

        migrationBuilder.CreateIndex(
            name: "ux_users_email",
            table: "users",
            column: "email",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "audit_logs");

        migrationBuilder.DropTable(
            name: "clinical_annotations");

        migrationBuilder.DropTable(
            name: "diary_shares");

        migrationBuilder.DropTable(
            name: "diary_pages");

        migrationBuilder.DropTable(
            name: "care_links");

        migrationBuilder.DropTable(
            name: "diaries");

        migrationBuilder.DropTable(
            name: "users");
    }
}
