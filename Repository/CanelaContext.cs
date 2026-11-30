using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;

namespace biblioteca
{
    public class CanelaContext : DbContext
    {
        public CanelaContext(DbContextOptions<CanelaContext> options) : base(options) { }
        public DbSet<clases.Categoria> Categorias { get; set; }
        public DbSet<clases.Usuario> Usuarios { get; set; }
        public DbSet<clases.Producto> Productos { get; set; }
        public DbSet<clases.Carrito> Carritos { get; set; }
        public DbSet<clases.DetalleCarrito> DetallesCarrito { get; set; }
        public DbSet<clases.Pedido> Pedidos { get; set; }
        public DbSet<clases.DetallePedido> DetallesPedido { get; set; }
        public DbSet<clases.PedidoEstadoHistorial> PedidoEstadoHistorial { get; set; }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<clases.Pedido>(entity =>
            {
                entity.HasIndex(p => p.FechaCreacion);
                entity.HasIndex(p => new { p.UsuarioId, p.FechaCreacion });
                entity.Property(p => p.Total).HasPrecision(18, 2);
                entity.HasOne(p => p.Usuario)
                      .WithMany()
                      .HasForeignKey(p => p.UsuarioId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<clases.DetallePedido>(entity =>
            {
                entity.HasIndex(d => d.PedidoId);
                entity.Property(d => d.PrecioUnitario).HasPrecision(18, 2);
                entity.Property(d => d.Subtotal).HasPrecision(18, 2);
                entity.HasOne(d => d.Pedido)
                      .WithMany(p => p.Detalles)
                      .HasForeignKey(d => d.PedidoId)
                      .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(d => d.Producto)
                      .WithMany()
                      .HasForeignKey(d => d.ProductoId)
                      .OnDelete(DeleteBehavior.SetNull);
            });

            modelBuilder.Entity<clases.PedidoEstadoHistorial>(entity =>
            {
                entity.HasIndex(h => new { h.PedidoId, h.Fecha });
                entity.HasOne(h => h.Pedido)
                      .WithMany(p => p.Historial)
                      .HasForeignKey(h => h.PedidoId)
                      .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}
