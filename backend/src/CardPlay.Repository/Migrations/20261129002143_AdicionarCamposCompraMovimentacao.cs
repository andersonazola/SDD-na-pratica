using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CardPlay.Repository.Migrations
{
    /// <inheritdoc />
    public partial class AdicionarCamposCompraMovimentacao : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "NomeProduto",
                table: "MovimentacoesCartao",
                type: "TEXT",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ProdutoId",
                table: "MovimentacoesCartao",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Quantidade",
                table: "MovimentacoesCartao",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Tipo",
                table: "MovimentacoesCartao",
                type: "TEXT",
                maxLength: 20,
                nullable: false,
                defaultValue: "Recarga");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "NomeProduto",
                table: "MovimentacoesCartao");

            migrationBuilder.DropColumn(
                name: "ProdutoId",
                table: "MovimentacoesCartao");

            migrationBuilder.DropColumn(
                name: "Quantidade",
                table: "MovimentacoesCartao");

            migrationBuilder.DropColumn(
                name: "Tipo",
                table: "MovimentacoesCartao");
        }
    }
}
