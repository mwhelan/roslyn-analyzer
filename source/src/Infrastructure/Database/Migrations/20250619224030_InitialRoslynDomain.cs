using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class InitialRoslynDomain : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "indexing_states",
                schema: "public",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    project_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    solution_path = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    last_full_index = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_updated = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    total_symbols_indexed = table.Column<int>(type: "integer", nullable: false),
                    error_count = table.Column<int>(type: "integer", nullable: false),
                    error_details = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    progress_percentage = table.Column<decimal>(type: "numeric", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_indexing_states", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "symbol_indexes",
                schema: "public",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    symbol_name = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    fully_qualified_name = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    kind = table.Column<int>(type: "integer", nullable: false),
                    project_id = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    declaration_file = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    declaration_line = table.Column<int>(type: "integer", nullable: false),
                    declaration_column = table.Column<int>(type: "integer", nullable: false),
                    last_indexed = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    file_content_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_symbol_indexes", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "dependency_relations",
                schema: "public",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    from_symbol_id = table.Column<Guid>(type: "uuid", nullable: false),
                    to_symbol_id = table.Column<Guid>(type: "uuid", nullable: false),
                    dependency_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    usage_count = table.Column<int>(type: "integer", nullable: false),
                    first_seen_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    last_seen_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_dependency_relations", x => x.id);
                    table.ForeignKey(
                        name: "fk_dependency_relations_symbol_indexes_from_symbol_id",
                        column: x => x.from_symbol_id,
                        principalSchema: "public",
                        principalTable: "symbol_indexes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_dependency_relations_symbol_indexes_to_symbol_id",
                        column: x => x.to_symbol_id,
                        principalSchema: "public",
                        principalTable: "symbol_indexes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "method_call_relations",
                schema: "public",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    caller_symbol_id = table.Column<Guid>(type: "uuid", nullable: false),
                    callee_symbol_id = table.Column<Guid>(type: "uuid", nullable: false),
                    file_path = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    line = table.Column<int>(type: "integer", nullable: false),
                    column = table.Column<int>(type: "integer", nullable: false),
                    is_direct_call = table.Column<bool>(type: "boolean", nullable: false),
                    is_awaited = table.Column<bool>(type: "boolean", nullable: true),
                    call_type = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_method_call_relations", x => x.id);
                    table.ForeignKey(
                        name: "fk_method_call_relations_symbol_indexes_callee_symbol_id",
                        column: x => x.callee_symbol_id,
                        principalSchema: "public",
                        principalTable: "symbol_indexes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_method_call_relations_symbol_indexes_caller_symbol_id",
                        column: x => x.caller_symbol_id,
                        principalSchema: "public",
                        principalTable: "symbol_indexes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "symbol_references",
                schema: "public",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    symbol_index_id = table.Column<Guid>(type: "uuid", nullable: false),
                    file_path = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    line = table.Column<int>(type: "integer", nullable: false),
                    column = table.Column<int>(type: "integer", nullable: false),
                    usage_kind = table.Column<int>(type: "integer", nullable: false),
                    code_snippet = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    context_json = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_symbol_references", x => x.id);
                    table.ForeignKey(
                        name: "fk_symbol_references_symbol_indexes_symbol_index_id",
                        column: x => x.symbol_index_id,
                        principalSchema: "public",
                        principalTable: "symbol_indexes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "type_hierarchies",
                schema: "public",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    base_symbol_id = table.Column<Guid>(type: "uuid", nullable: false),
                    derived_symbol_id = table.Column<Guid>(type: "uuid", nullable: false),
                    relationship_kind = table.Column<int>(type: "integer", nullable: false),
                    is_direct = table.Column<bool>(type: "boolean", nullable: false),
                    depth = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_type_hierarchies", x => x.id);
                    table.ForeignKey(
                        name: "fk_type_hierarchies_symbol_indexes_base_symbol_id",
                        column: x => x.base_symbol_id,
                        principalSchema: "public",
                        principalTable: "symbol_indexes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_type_hierarchies_symbol_indexes_derived_symbol_id",
                        column: x => x.derived_symbol_id,
                        principalSchema: "public",
                        principalTable: "symbol_indexes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_dependency_relations_dependency_type",
                schema: "public",
                table: "dependency_relations",
                column: "dependency_type");

            migrationBuilder.CreateIndex(
                name: "ix_dependency_relations_from_symbol_id",
                schema: "public",
                table: "dependency_relations",
                column: "from_symbol_id");

            migrationBuilder.CreateIndex(
                name: "ix_dependency_relations_from_symbol_id_to_symbol_id",
                schema: "public",
                table: "dependency_relations",
                columns: new[] { "from_symbol_id", "to_symbol_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_dependency_relations_to_symbol_id",
                schema: "public",
                table: "dependency_relations",
                column: "to_symbol_id");

            migrationBuilder.CreateIndex(
                name: "ix_dependency_relations_usage_count",
                schema: "public",
                table: "dependency_relations",
                column: "usage_count");

            migrationBuilder.CreateIndex(
                name: "ix_indexing_states_last_updated",
                schema: "public",
                table: "indexing_states",
                column: "last_updated");

            migrationBuilder.CreateIndex(
                name: "ix_indexing_states_project_id",
                schema: "public",
                table: "indexing_states",
                column: "project_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_indexing_states_status",
                schema: "public",
                table: "indexing_states",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "ix_method_call_relations_call_type",
                schema: "public",
                table: "method_call_relations",
                column: "call_type");

            migrationBuilder.CreateIndex(
                name: "ix_method_call_relations_callee_symbol_id",
                schema: "public",
                table: "method_call_relations",
                column: "callee_symbol_id");

            migrationBuilder.CreateIndex(
                name: "ix_method_call_relations_caller_symbol_id",
                schema: "public",
                table: "method_call_relations",
                column: "caller_symbol_id");

            migrationBuilder.CreateIndex(
                name: "ix_method_call_relations_caller_symbol_id_callee_symbol_id",
                schema: "public",
                table: "method_call_relations",
                columns: new[] { "caller_symbol_id", "callee_symbol_id" });

            migrationBuilder.CreateIndex(
                name: "ix_method_call_relations_file_path_line_column",
                schema: "public",
                table: "method_call_relations",
                columns: new[] { "file_path", "line", "column" });

            migrationBuilder.CreateIndex(
                name: "ix_symbol_indexes_declaration_file",
                schema: "public",
                table: "symbol_indexes",
                column: "declaration_file");

            migrationBuilder.CreateIndex(
                name: "ix_symbol_indexes_file_content_hash",
                schema: "public",
                table: "symbol_indexes",
                column: "file_content_hash");

            migrationBuilder.CreateIndex(
                name: "ix_symbol_indexes_fully_qualified_name",
                schema: "public",
                table: "symbol_indexes",
                column: "fully_qualified_name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_symbol_indexes_project_id_kind",
                schema: "public",
                table: "symbol_indexes",
                columns: new[] { "project_id", "kind" });

            migrationBuilder.CreateIndex(
                name: "ix_symbol_indexes_symbol_name",
                schema: "public",
                table: "symbol_indexes",
                column: "symbol_name");

            migrationBuilder.CreateIndex(
                name: "ix_symbol_references_file_path_line_column",
                schema: "public",
                table: "symbol_references",
                columns: new[] { "file_path", "line", "column" });

            migrationBuilder.CreateIndex(
                name: "ix_symbol_references_symbol_index_id",
                schema: "public",
                table: "symbol_references",
                column: "symbol_index_id");

            migrationBuilder.CreateIndex(
                name: "ix_symbol_references_usage_kind",
                schema: "public",
                table: "symbol_references",
                column: "usage_kind");

            migrationBuilder.CreateIndex(
                name: "ix_type_hierarchies_base_symbol_id",
                schema: "public",
                table: "type_hierarchies",
                column: "base_symbol_id");

            migrationBuilder.CreateIndex(
                name: "ix_type_hierarchies_base_symbol_id_derived_symbol_id",
                schema: "public",
                table: "type_hierarchies",
                columns: new[] { "base_symbol_id", "derived_symbol_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_type_hierarchies_depth",
                schema: "public",
                table: "type_hierarchies",
                column: "depth");

            migrationBuilder.CreateIndex(
                name: "ix_type_hierarchies_derived_symbol_id",
                schema: "public",
                table: "type_hierarchies",
                column: "derived_symbol_id");

            migrationBuilder.CreateIndex(
                name: "ix_type_hierarchies_relationship_kind",
                schema: "public",
                table: "type_hierarchies",
                column: "relationship_kind");

            migrationBuilder.CreateIndex(
                name: "ix_type_hierarchies_relationship_kind_is_direct",
                schema: "public",
                table: "type_hierarchies",
                columns: new[] { "relationship_kind", "is_direct" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "dependency_relations",
                schema: "public");

            migrationBuilder.DropTable(
                name: "indexing_states",
                schema: "public");

            migrationBuilder.DropTable(
                name: "method_call_relations",
                schema: "public");

            migrationBuilder.DropTable(
                name: "symbol_references",
                schema: "public");

            migrationBuilder.DropTable(
                name: "type_hierarchies",
                schema: "public");

            migrationBuilder.DropTable(
                name: "symbol_indexes",
                schema: "public");
        }
    }
}
