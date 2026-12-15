using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ChatApp.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class KhoiTaoCSDL_V1_addGinTrigram : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("CREATE EXTENSION IF NOT EXISTS pg_trgm;");
            migrationBuilder.Sql(
                "CREATE INDEX IF NOT EXISTS ix_message_content_trgm ON \"Message\" USING gin (lower(\"Content\") gin_trgm_ops);");
            migrationBuilder.Sql(
                "CREATE INDEX IF NOT EXISTS ix_conversation_roomname_trgm ON \"Conversation\" USING gin (lower(\"RoomName\") gin_trgm_ops);");
            migrationBuilder.Sql(
                "CREATE INDEX IF NOT EXISTS ix_user_fullname_trgm ON \"User\" USING gin (lower(\"FullName\") gin_trgm_ops);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP INDEX IF EXISTS ix_user_fullname_trgm;");
            migrationBuilder.Sql("DROP INDEX IF EXISTS ix_conversation_roomname_trgm;");
            migrationBuilder.Sql("DROP INDEX IF EXISTS ix_message_content_trgm;");
        }
    }
}
