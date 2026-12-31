using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TicketGuard.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddOrderSeatsAndHolder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "HolderId",
                table: "Orders",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "OrderSeats",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Price = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    EventSeatId = table.Column<long>(type: "bigint", nullable: false),
                    OrderId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderSeats", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OrderSeats_EventSeats_EventSeatId",
                        column: x => x.EventSeatId,
                        principalTable: "EventSeats",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrderSeats_Orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Orders_EventId_HolderId",
                table: "Orders",
                columns: new[] { "EventId", "HolderId" },
                unique: true,
                filter: "[HolderId] IS NOT NULL AND [Status] IN ('Pending', 'Processing')");

            migrationBuilder.CreateIndex(
                name: "IX_OrderSeats_EventSeatId",
                table: "OrderSeats",
                column: "EventSeatId");

            migrationBuilder.CreateIndex(
                name: "IX_OrderSeats_OrderId_EventSeatId",
                table: "OrderSeats",
                columns: new[] { "OrderId", "EventSeatId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OrderSeats");

            migrationBuilder.DropIndex(
                name: "IX_Orders_EventId_HolderId",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "HolderId",
                table: "Orders");
        }
    }
}
