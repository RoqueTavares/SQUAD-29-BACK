using Microsoft.EntityFrameworkCore;

namespace RSIV.Infrastructure.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    // DbSet<Entidade> serão adicionados conforme as migrations forem criadas pelo agente dba
}
