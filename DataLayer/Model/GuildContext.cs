using DataLayer.Model.GlobalData.GlobalUsers;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static System.Environment;

namespace DataLayer.Model;
public class GuildContext : DbContext
{
    public DbSet<DiscordUserTest> DiscordUsers { get; set; }
    public DbSet<DiscordGuild> DiscordGuilds { get; set; }
    public DbSet<GuildServicePresence> GuildServicePresences { get; set; }

    public string DbPath { get; }

    public GuildContext()
    {
        const SpecialFolder localApplicationData = SpecialFolder.LocalApplicationData;
        string path = GetFolderPath(localApplicationData);
        DbPath = Path.Join(path, "blogging.db");
    }

    protected override void OnConfiguring(DbContextOptionsBuilder options)
        => options.UseSqlite($"Data Source={DbPath}");
}
