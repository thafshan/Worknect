
using Microsoft.EntityFrameworkCore;

namespace Worknect.Api.Data;

public class WorknectDbContext : DbContext
{
    public WorknectDbContext(
        DbContextOptions<WorknectDbContext> options)
        : base(options)
    {
    }
}
