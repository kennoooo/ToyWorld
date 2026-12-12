using System.Data.Entity;

namespace ToyWorld
{
    /// <summary>Контекст Entity Framework для базы данных (подключение «ToyWorldEntities» в App.config).</summary>
    public class ToyWorldEntities : DbContext
    {
        static ToyWorldEntities()
        {
            // Схема БД уже создана скриптом db/schema.sql, поэтому автоматическое создание/миграции отключены
            Database.SetInitializer<ToyWorldEntities>(null);
        }

        public ToyWorldEntities() : base("name=ToyWorldEntities")
        {
        }

        public virtual DbSet<Roles> Roles { get; set; }
        public virtual DbSet<Users> Users { get; set; }
        public virtual DbSet<Categories> Categories { get; set; }
        public virtual DbSet<Manufacturers> Manufacturers { get; set; }
        public virtual DbSet<Suppliers> Suppliers { get; set; }
        public virtual DbSet<Units> Units { get; set; }
        public virtual DbSet<Products> Products { get; set; }
        public virtual DbSet<PickupPoints> PickupPoints { get; set; }
        public virtual DbSet<OrderStatuses> OrderStatuses { get; set; }
        public virtual DbSet<Orders> Orders { get; set; }
        public virtual DbSet<OrderItems> OrderItems { get; set; }

        protected override void OnModelCreating(DbModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Products>().Property(p => p.Price).HasPrecision(10, 2);
            modelBuilder.Entity<Products>().Property(p => p.Discount).HasPrecision(5, 2);
        }
    }
}
