using ConexaoSolidaria.Api.Dominio;
using Microsoft.EntityFrameworkCore;

namespace ConexaoSolidaria.Api.Dados;

/// <summary>Banco campanhas_db, de propriedade da API.</summary>
public class CampanhasDbContext(DbContextOptions<CampanhasDbContext> options) : DbContext(options)
{
    public DbSet<Campanha> Campanhas => Set<Campanha>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Campanha>(e =>
        {
            e.ToTable("campanhas");
            e.Property(c => c.Id).HasColumnName("id").ValueGeneratedNever();
            e.Property(c => c.Titulo).HasColumnName("titulo").HasMaxLength(150);
            e.Property(c => c.Descricao).HasColumnName("descricao").HasMaxLength(2000);
            e.Property(c => c.DataInicio).HasColumnName("data_inicio");
            e.Property(c => c.DataFim).HasColumnName("data_fim");
            e.Property(c => c.MetaFinanceira).HasColumnName("meta_financeira").HasPrecision(18, 2);
            e.Property(c => c.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(20);
            e.HasIndex(c => c.Status);
        });

        modelBuilder.Entity<Usuario>(e =>
        {
            e.ToTable("usuarios");
            e.Property(u => u.Id).HasColumnName("id").ValueGeneratedNever();
            e.Property(u => u.NomeCompleto).HasColumnName("nome_completo").HasMaxLength(150);
            e.Property(u => u.Email).HasColumnName("email").HasMaxLength(254);
            e.Property(u => u.Cpf).HasColumnName("cpf").HasMaxLength(11);
            e.Property(u => u.SenhaHash).HasColumnName("senha_hash").HasMaxLength(100);
            e.Property(u => u.Perfil).HasColumnName("perfil").HasMaxLength(20);
            e.HasIndex(u => u.Email).IsUnique();
        });
    }
}
