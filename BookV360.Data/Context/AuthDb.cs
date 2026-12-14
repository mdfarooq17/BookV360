using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
namespace BookV360.Data;
public class AuthDb(DbContextOptions<AuthDb> options):IdentityDbContext<IdentityUser>(options){}
