using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Organization.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class InitialOrganization : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DocumentIdSequences",
                columns: table => new
                {
                    DocumentType = table.Column<int>(type: "integer", nullable: false),
                    LastValue = table.Column<decimal>(type: "numeric(20,0)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DocumentIdSequences", x => x.DocumentType);
                });

            migrationBuilder.CreateTable(
                name: "DocumentNumberRegistries",
                columns: table => new
                {
                    DocumentId = table.Column<decimal>(type: "numeric(20,0)", nullable: false),
                    DocumentType = table.Column<int>(type: "integer", nullable: false),
                    Year = table.Column<int>(type: "integer", nullable: false),
                    Prefix = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: false),
                    Sequence = table.Column<int>(type: "integer", nullable: false),
                    Number = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DocumentNumberRegistries", x => x.DocumentId);
                });

            migrationBuilder.CreateTable(
                name: "DocumentNumberSequences",
                columns: table => new
                {
                    Year = table.Column<int>(type: "integer", nullable: false),
                    Prefix = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: false),
                    LastValue = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DocumentNumberSequences", x => new { x.Year, x.Prefix });
                });

            migrationBuilder.CreateTable(
                name: "SubdivisionCharacteristicDocuments",
                columns: table => new
                {
                    Id = table.Column<decimal>(type: "numeric(20,0)", nullable: false),
                    EffectiveDate = table.Column<DateOnly>(type: "date", nullable: false),
                    DocumentNumber = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: false),
                    DocumentNumberYear = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedBy = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SubdivisionCharacteristicDocuments", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SubdivisionCharacteristics",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Unit = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SubdivisionCharacteristics", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Subdivisions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    IsFolder = table.Column<bool>(type: "boolean", nullable: false),
                    ParentId = table.Column<int>(type: "integer", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Subdivisions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Subdivisions_Subdivisions_ParentId",
                        column: x => x.ParentId,
                        principalTable: "Subdivisions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SubdivisionCharacteristicDocumentLines",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    DocumentId = table.Column<decimal>(type: "numeric(20,0)", nullable: false),
                    SubdivisionId = table.Column<int>(type: "integer", nullable: false),
                    CharacteristicId = table.Column<int>(type: "integer", nullable: false),
                    Value = table.Column<decimal>(type: "numeric(28,8)", precision: 28, scale: 8, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SubdivisionCharacteristicDocumentLines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SubdivisionCharacteristicDocumentLines_SubdivisionCharacter~",
                        column: x => x.CharacteristicId,
                        principalTable: "SubdivisionCharacteristics",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SubdivisionCharacteristicDocumentLines_SubdivisionCharacte~1",
                        column: x => x.DocumentId,
                        principalTable: "SubdivisionCharacteristicDocuments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SubdivisionCharacteristicDocumentLines_Subdivisions_Subdivi~",
                        column: x => x.SubdivisionId,
                        principalTable: "Subdivisions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SubdivisionCharacteristicRegisterEntries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    DocumentLineId = table.Column<int>(type: "integer", nullable: false),
                    SubdivisionId = table.Column<int>(type: "integer", nullable: false),
                    CharacteristicId = table.Column<int>(type: "integer", nullable: false),
                    Unit = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    EffectiveDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Value = table.Column<decimal>(type: "numeric(28,8)", precision: 28, scale: 8, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SubdivisionCharacteristicRegisterEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SubdivisionCharacteristicRegisterEntries_SubdivisionCharact~",
                        column: x => x.CharacteristicId,
                        principalTable: "SubdivisionCharacteristics",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SubdivisionCharacteristicRegisterEntries_SubdivisionCharac~1",
                        column: x => x.DocumentLineId,
                        principalTable: "SubdivisionCharacteristicDocumentLines",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SubdivisionCharacteristicRegisterEntries_Subdivisions_Subdi~",
                        column: x => x.SubdivisionId,
                        principalTable: "Subdivisions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DocumentNumberRegistries_Year_Number",
                table: "DocumentNumberRegistries",
                columns: new[] { "Year", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SubdivisionCharacteristicDocumentLines_CharacteristicId",
                table: "SubdivisionCharacteristicDocumentLines",
                column: "CharacteristicId");

            migrationBuilder.CreateIndex(
                name: "IX_SubdivisionCharacteristicDocumentLines_DocumentId",
                table: "SubdivisionCharacteristicDocumentLines",
                column: "DocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_SubdivisionCharacteristicDocumentLines_DocumentId_Subdivisi~",
                table: "SubdivisionCharacteristicDocumentLines",
                columns: new[] { "DocumentId", "SubdivisionId", "CharacteristicId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SubdivisionCharacteristicDocumentLines_SubdivisionId",
                table: "SubdivisionCharacteristicDocumentLines",
                column: "SubdivisionId");

            migrationBuilder.CreateIndex(
                name: "IX_SubdivisionCharacteristicDocuments_EffectiveDate",
                table: "SubdivisionCharacteristicDocuments",
                column: "EffectiveDate");

            migrationBuilder.CreateIndex(
                name: "IX_SubdivisionCharacteristicRegisterEntries_CharacteristicId",
                table: "SubdivisionCharacteristicRegisterEntries",
                column: "CharacteristicId");

            migrationBuilder.CreateIndex(
                name: "IX_SubdivisionCharacteristicRegisterEntries_DocumentLineId",
                table: "SubdivisionCharacteristicRegisterEntries",
                column: "DocumentLineId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SubdivisionCharacteristicRegisterEntries_EffectiveDate",
                table: "SubdivisionCharacteristicRegisterEntries",
                column: "EffectiveDate");

            migrationBuilder.CreateIndex(
                name: "IX_SubdivisionCharacteristicRegisterEntries_SubdivisionId_Char~",
                table: "SubdivisionCharacteristicRegisterEntries",
                columns: new[] { "SubdivisionId", "CharacteristicId", "EffectiveDate" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SubdivisionCharacteristics_Name",
                table: "SubdivisionCharacteristics",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Subdivisions_Name",
                table: "Subdivisions",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Subdivisions_ParentId",
                table: "Subdivisions",
                column: "ParentId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DocumentIdSequences");

            migrationBuilder.DropTable(
                name: "DocumentNumberRegistries");

            migrationBuilder.DropTable(
                name: "DocumentNumberSequences");

            migrationBuilder.DropTable(
                name: "SubdivisionCharacteristicRegisterEntries");

            migrationBuilder.DropTable(
                name: "SubdivisionCharacteristicDocumentLines");

            migrationBuilder.DropTable(
                name: "SubdivisionCharacteristics");

            migrationBuilder.DropTable(
                name: "SubdivisionCharacteristicDocuments");

            migrationBuilder.DropTable(
                name: "Subdivisions");
        }
    }
}
