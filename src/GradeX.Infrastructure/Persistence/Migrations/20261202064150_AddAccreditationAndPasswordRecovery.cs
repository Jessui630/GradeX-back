using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GradeX.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAccreditationAndPasswordRecovery : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DescripcionProfesional",
                table: "Especialista",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EstadoAcreditacion",
                table: "Especialista",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "PERFIL_INCOMPLETO")
                .Annotation("Relational:DefaultConstraintName", "DF_Especialista_EstadoAcreditacion");

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaResolucionAcreditacion",
                table: "Especialista",
                type: "datetime2(0)",
                precision: 0,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaSolicitudAcreditacion",
                table: "Especialista",
                type: "datetime2(0)",
                precision: 0,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FormacionAcademica",
                table: "Especialista",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IdAdminResolucion",
                table: "Especialista",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Institucion",
                table: "Especialista",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ObservacionesAdmin",
                table: "Especialista",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "OrigenDemo",
                table: "Especialista",
                type: "bit",
                nullable: false,
                defaultValue: false)
                .Annotation("Relational:DefaultConstraintName", "DF_Especialista_OrigenDemo");

            migrationBuilder.AddColumn<string>(
                name: "Profesion",
                table: "Especialista",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AcreditacionCategoria",
                columns: table => new
                {
                    IdAcreditacionCategoria = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdEspecialista = table.Column<int>(type: "int", nullable: false),
                    IdCategoria = table.Column<int>(type: "int", nullable: false),
                    Estado = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false, defaultValue: "SOLICITADA")
                        .Annotation("Relational:DefaultConstraintName", "DF_AcreditacionCategoria_Estado"),
                    Observaciones = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    FechaSolicitud = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysdatetime())")
                        .Annotation("Relational:DefaultConstraintName", "DF_AcreditacionCategoria_FechaSolicitud"),
                    FechaResolucion = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true),
                    IdAdminResolucion = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AcreditacionCategoria", x => x.IdAcreditacionCategoria);
                    table.ForeignKey(
                        name: "FK_AcreditacionCategoria_Categoria",
                        column: x => x.IdCategoria,
                        principalTable: "Categoria",
                        principalColumn: "IdCategoria");
                    table.ForeignKey(
                        name: "FK_AcreditacionCategoria_Especialista",
                        column: x => x.IdEspecialista,
                        principalTable: "Especialista",
                        principalColumn: "IdEspecialista",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DocumentoAcreditacion",
                columns: table => new
                {
                    IdDocumento = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdEspecialista = table.Column<int>(type: "int", nullable: false),
                    IdCategoria = table.Column<int>(type: "int", nullable: true),
                    TipoDocumento = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    NombreOriginal = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    ClaveAlmacenamiento = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    TipoContenido = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    TamanoBytes = table.Column<long>(type: "bigint", nullable: false),
                    HashSha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    FechaCarga = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysdatetime())")
                        .Annotation("Relational:DefaultConstraintName", "DF_DocumentoAcreditacion_Fecha"),
                    Activo = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                        .Annotation("Relational:DefaultConstraintName", "DF_DocumentoAcreditacion_Activo")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DocumentoAcreditacion", x => x.IdDocumento);
                    table.ForeignKey(
                        name: "FK_DocumentoAcreditacion_Categoria",
                        column: x => x.IdCategoria,
                        principalTable: "Categoria",
                        principalColumn: "IdCategoria");
                    table.ForeignKey(
                        name: "FK_DocumentoAcreditacion_Especialista",
                        column: x => x.IdEspecialista,
                        principalTable: "Especialista",
                        principalColumn: "IdEspecialista",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "HistorialAcreditacion",
                columns: table => new
                {
                    IdHistorial = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdEspecialista = table.Column<int>(type: "int", nullable: false),
                    EstadoAnterior = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    EstadoNuevo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Accion = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Observaciones = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    IdAdmin = table.Column<int>(type: "int", nullable: true),
                    Fecha = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysdatetime())")
                        .Annotation("Relational:DefaultConstraintName", "DF_HistorialAcreditacion_Fecha")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HistorialAcreditacion", x => x.IdHistorial);
                    table.ForeignKey(
                        name: "FK_HistorialAcreditacion_Admin",
                        column: x => x.IdAdmin,
                        principalTable: "Usuario",
                        principalColumn: "IdUsuario");
                    table.ForeignKey(
                        name: "FK_HistorialAcreditacion_Especialista",
                        column: x => x.IdEspecialista,
                        principalTable: "Especialista",
                        principalColumn: "IdEspecialista",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TokenRecuperacionContrasena",
                columns: table => new
                {
                    IdToken = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IdUsuario = table.Column<int>(type: "int", nullable: false),
                    TokenHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false, defaultValueSql: "(sysdatetime())")
                        .Annotation("Relational:DefaultConstraintName", "DF_TokenRecuperacion_FechaCreacion"),
                    FechaExpiracion = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false),
                    FechaUso = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TokenRecuperacionContrasena", x => x.IdToken);
                    table.ForeignKey(
                        name: "FK_TokenRecuperacion_Usuario",
                        column: x => x.IdUsuario,
                        principalTable: "Usuario",
                        principalColumn: "IdUsuario",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Especialista_IdAdminResolucion",
                table: "Especialista",
                column: "IdAdminResolucion");

            migrationBuilder.CreateIndex(
                name: "IX_AcreditacionCategoria_IdCategoria",
                table: "AcreditacionCategoria",
                column: "IdCategoria");

            migrationBuilder.CreateIndex(
                name: "UQ_AcreditacionCategoria_EspecialistaCategoria",
                table: "AcreditacionCategoria",
                columns: new[] { "IdEspecialista", "IdCategoria" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DocumentoAcreditacion_Especialista",
                table: "DocumentoAcreditacion",
                columns: new[] { "IdEspecialista", "Activo" });

            migrationBuilder.CreateIndex(
                name: "IX_DocumentoAcreditacion_IdCategoria",
                table: "DocumentoAcreditacion",
                column: "IdCategoria");

            migrationBuilder.CreateIndex(
                name: "UQ_DocumentoAcreditacion_Clave",
                table: "DocumentoAcreditacion",
                column: "ClaveAlmacenamiento",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_HistorialAcreditacion_Especialista",
                table: "HistorialAcreditacion",
                columns: new[] { "IdEspecialista", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_HistorialAcreditacion_IdAdmin",
                table: "HistorialAcreditacion",
                column: "IdAdmin");

            migrationBuilder.CreateIndex(
                name: "IX_TokenRecuperacion_Usuario",
                table: "TokenRecuperacionContrasena",
                columns: new[] { "IdUsuario", "FechaUso" });

            migrationBuilder.CreateIndex(
                name: "UQ_TokenRecuperacion_TokenHash",
                table: "TokenRecuperacionContrasena",
                column: "TokenHash",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Especialista_AdminResolucion",
                table: "Especialista",
                column: "IdAdminResolucion",
                principalTable: "Usuario",
                principalColumn: "IdUsuario");

            migrationBuilder.Sql("""
                IF NOT EXISTS (SELECT 1 FROM dbo.TipoNotificacion WHERE Codigo = N'ACREDITACION')
                    INSERT INTO dbo.TipoNotificacion (Codigo, Nombre)
                    VALUES (N'ACREDITACION', N'Acreditación de especialista');
                """);
            // La columna se agrega en este mismo lote; SQL Server debe compilar
            // la actualización en un lote dinámico posterior.
            migrationBuilder.Sql("""
                EXEC(N'UPDATE e
                    SET e.EstadoAcreditacion = CASE
                        WHEN e.Estado = N''ACTIVO'' THEN N''ACREDITADO''
                        ELSE N''PERFIL_INCOMPLETO''
                    END
                    FROM dbo.Especialista e
                    WHERE e.EstadoAcreditacion = N''PERFIL_INCOMPLETO'';');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Especialista_AdminResolucion",
                table: "Especialista");

            migrationBuilder.DropTable(
                name: "AcreditacionCategoria");

            migrationBuilder.DropTable(
                name: "DocumentoAcreditacion");

            migrationBuilder.DropTable(
                name: "HistorialAcreditacion");

            migrationBuilder.DropTable(
                name: "TokenRecuperacionContrasena");

            migrationBuilder.DropIndex(
                name: "IX_Especialista_IdAdminResolucion",
                table: "Especialista");

            migrationBuilder.DropColumn(
                name: "DescripcionProfesional",
                table: "Especialista");

            migrationBuilder.DropColumn(
                name: "EstadoAcreditacion",
                table: "Especialista")
                .Annotation("Relational:DefaultConstraintName", "DF_Especialista_EstadoAcreditacion");

            migrationBuilder.DropColumn(
                name: "FechaResolucionAcreditacion",
                table: "Especialista");

            migrationBuilder.DropColumn(
                name: "FechaSolicitudAcreditacion",
                table: "Especialista");

            migrationBuilder.DropColumn(
                name: "FormacionAcademica",
                table: "Especialista");

            migrationBuilder.DropColumn(
                name: "IdAdminResolucion",
                table: "Especialista");

            migrationBuilder.DropColumn(
                name: "Institucion",
                table: "Especialista");

            migrationBuilder.DropColumn(
                name: "ObservacionesAdmin",
                table: "Especialista");

            migrationBuilder.DropColumn(
                name: "OrigenDemo",
                table: "Especialista")
                .Annotation("Relational:DefaultConstraintName", "DF_Especialista_OrigenDemo");

            migrationBuilder.DropColumn(
                name: "Profesion",
                table: "Especialista");
        }
    }
}
