using KeervaBotonics.API.Models;
using BCrypt.Net;

namespace KeervaBotonics.API.Data
{
    public static class SeedData
    {
        public static void Seed(AppDbContext context)
        {
            const string adminEmail = "admin@keerva.com";
            const string adminPassword = "Admin@123";

            // Seed or refresh the admin user so the credentials stay in sync.
            var adminUser = context.AdminUsers.FirstOrDefault(u => u.Email == adminEmail);
            if (adminUser == null)
            {
                adminUser = new AdminUser
                {
                    FullName = "Admin User",
                    Email = adminEmail,
                    Role = "SuperAdmin",
                    IsActive = true,
                    FailedLoginAttempts = 0
                };
                context.AdminUsers.Add(adminUser);
            }

            adminUser.FullName = "Admin User";
            adminUser.Email = adminEmail;
            adminUser.PasswordHash = BCrypt.Net.BCrypt.HashPassword(adminPassword, workFactor: 12);
            adminUser.Role = "SuperAdmin";
            adminUser.IsActive = true;
            adminUser.FailedLoginAttempts = 0;
            adminUser.LockedUntil = null;

            // Seed Categories
            if (!context.Categories.Any())
            {
                var categories = new List<Category>
                {
                    new Category { Name = "Herbal Teas", Slug = "herbal-teas", Description = "Pure herbal tea blends" },
                    new Category { Name = "Spices", Slug = "spices", Description = "Organic spices and seasonings" },
                    new Category { Name = "Powders", Slug = "powders", Description = "Medicinal powders" },
                    new Category { Name = "Oils", Slug = "oils", Description = "Essential and carrier oils" },
                    new Category { Name = "Supplements", Slug = "supplements", Description = "Natural supplements" }
                };
                context.Categories.AddRange(categories);
            }

            context.SaveChanges();

            // Seed Products
            if (!context.Products.Any())
            {
                var categories = context.Categories.ToList();
                
                var products = new List<Product>
                {
                    new Product
                    {
                        CategoryId = categories.FirstOrDefault(c => c.Slug == "herbal-teas")!.CategoryId,
                        Name = "Organic Tulsi Tea",
                        Slug = "organic-tulsi-tea",
                        ShortDescription = "Pure Tulsi leaves for immunity",
                        FullDescription = "Our pure organic Tulsi tea is made from the finest Tulsi leaves. Known for its immune-boosting properties and refreshing taste.",
                        KeyBenefits = "Boosts immunity|Reduces stress|Aids digestion",
                        Price = 299.99m,
                        StockQuantity = 50,
                        PrimaryImageUrl = "/uploads/products/tulsi-tea.jpg",
                        IsFeatured = true,
                        IsActive = true
                    },
                    new Product
                    {
                        CategoryId = categories.FirstOrDefault(c => c.Slug == "herbal-teas")!.CategoryId,
                        Name = "Ginger Honey Tea",
                        Slug = "ginger-honey-tea",
                        ShortDescription = "Warm ginger with natural honey",
                        FullDescription = "A soothing blend of organic ginger root and pure honey for a warming cup of tea.",
                        KeyBenefits = "Warms body|Aids digestion|Soothes throat",
                        Price = 249.99m,
                        StockQuantity = 40,
                        PrimaryImageUrl = "/uploads/products/ginger-tea.jpg",
                        IsFeatured = true,
                        IsActive = true
                    },
                    new Product
                    {
                        CategoryId = categories.FirstOrDefault(c => c.Slug == "spices")!.CategoryId,
                        Name = "Turmeric Powder",
                        Slug = "turmeric-powder",
                        ShortDescription = "Pure organic turmeric",
                        FullDescription = "High-quality turmeric powder rich in curcumin, perfect for cooking and wellness.",
                        KeyBenefits = "Anti-inflammatory|Rich in antioxidants|Aids healing",
                        Price = 199.99m,
                        StockQuantity = 100,
                        PrimaryImageUrl = "/uploads/products/turmeric.jpg",
                        IsFeatured = true,
                        IsActive = true
                    },
                    new Product
                    {
                        CategoryId = categories.FirstOrDefault(c => c.Slug == "spices")!.CategoryId,
                        Name = "Black Pepper Powder",
                        Slug = "black-pepper-powder",
                        ShortDescription = "Premium black pepper",
                        FullDescription = "Freshly ground black pepper from quality peppercorns.",
                        KeyBenefits = "Enhances digestion|Rich flavor|Natural spice",
                        Price = 149.99m,
                        StockQuantity = 75,
                        PrimaryImageUrl = "/uploads/products/pepper.jpg",
                        IsActive = true
                    },
                    new Product
                    {
                        CategoryId = categories.FirstOrDefault(c => c.Slug == "powders")!.CategoryId,
                        Name = "Ashwagandha Powder",
                        Slug = "ashwagandha-powder",
                        ShortDescription = "Stress relief supplement",
                        FullDescription = "Pure Ashwagandha powder to help manage stress and anxiety naturally.",
                        KeyBenefits = "Reduces stress|Improves sleep|Boosts immunity",
                        Price = 349.99m,
                        StockQuantity = 30,
                        PrimaryImageUrl = "/uploads/products/ashwagandha.jpg",
                        IsFeatured = true,
                        IsActive = true
                    },
                    new Product
                    {
                        CategoryId = categories.FirstOrDefault(c => c.Slug == "powders")!.CategoryId,
                        Name = "Neem Powder",
                        Slug = "neem-powder",
                        ShortDescription = "Purifying neem powder",
                        FullDescription = "Organic neem powder known for its purifying and detoxifying properties.",
                        KeyBenefits = "Purifies blood|Supports skin health|Detoxifies",
                        Price = 279.99m,
                        StockQuantity = 45,
                        PrimaryImageUrl = "/uploads/products/neem.jpg",
                        IsActive = true
                    },
                    new Product
                    {
                        CategoryId = categories.FirstOrDefault(c => c.Slug == "oils")!.CategoryId,
                        Name = "Coconut Oil",
                        Slug = "coconut-oil",
                        ShortDescription = "Pure virgin coconut oil",
                        FullDescription = "Cold-pressed virgin coconut oil for cooking and wellness.",
                        KeyBenefits = "Supports heart health|Good for skin|Cooking oil",
                        Price = 399.99m,
                        StockQuantity = 25,
                        PrimaryImageUrl = "/uploads/products/coconut-oil.jpg",
                        IsActive = true
                    },
                    new Product
                    {
                        CategoryId = categories.FirstOrDefault(c => c.Slug == "supplements")!.CategoryId,
                        Name = "Vitamin C Supplement",
                        Slug = "vitamin-c-supplement",
                        ShortDescription = "Natural vitamin C boost",
                        FullDescription = "Natural vitamin C supplement to boost immunity.",
                        KeyBenefits = "Boosts immunity|Supports antioxidants|Skin health",
                        Price = 449.99m,
                        StockQuantity = 20,
                        PrimaryImageUrl = "/uploads/products/vitamin-c.jpg",
                        IsFeatured = true,
                        IsActive = true
                    },
                    new Product
                    {
                        CategoryId = categories.FirstOrDefault(c => c.Slug == "herbal-teas")!.CategoryId,
                        Name = "Green Tea with Herbs",
                        Slug = "green-tea-herbs",
                        ShortDescription = "Premium green tea blend",
                        FullDescription = "A refreshing blend of green tea with aromatic herbs.",
                        KeyBenefits = "Antioxidants|Energy boost|Metabolism support",
                        Price = 269.99m,
                        StockQuantity = 35,
                        PrimaryImageUrl = "/uploads/products/green-tea.jpg",
                        IsActive = true
                    },
                    new Product
                    {
                        CategoryId = categories.FirstOrDefault(c => c.Slug == "spices")!.CategoryId,
                        Name = "Cinnamon Powder",
                        Slug = "cinnamon-powder",
                        ShortDescription = "Sweet cinnamon powder",
                        FullDescription = "Pure cinnamon powder with natural sweetness.",
                        KeyBenefits = "Regulates blood sugar|Anti-inflammatory|Flavor enhancer",
                        Price = 199.99m,
                        StockQuantity = 60,
                        PrimaryImageUrl = "/uploads/products/cinnamon.jpg",
                        IsActive = true
                    },
                    new Product
                    {
                        CategoryId = categories.FirstOrDefault(c => c.Slug == "powders")!.CategoryId,
                        Name = "Triphala Powder",
                        Slug = "triphala-powder",
                        ShortDescription = "Digestive wellness blend",
                        FullDescription = "Traditional Ayurvedic blend of three fruits for digestive health.",
                        KeyBenefits = "Aids digestion|Detoxifies|Improves gut health",
                        Price = 289.99m,
                        StockQuantity = 40,
                        PrimaryImageUrl = "/uploads/products/triphala.jpg",
                        IsActive = true
                    },
                    new Product
                    {
                        CategoryId = categories.FirstOrDefault(c => c.Slug == "oils")!.CategoryId,
                        Name = "Sesame Oil",
                        Slug = "sesame-oil",
                        ShortDescription = "Pure sesame oil",
                        FullDescription = "Cold-pressed sesame oil for cooking and massage.",
                        KeyBenefits = "Rich flavor|Supports bone health|Massage oil",
                        Price = 349.99m,
                        StockQuantity = 30,
                        PrimaryImageUrl = "/uploads/products/sesame-oil.jpg",
                        IsActive = true
                    },
                    new Product
                    {
                        CategoryId = categories.FirstOrDefault(c => c.Slug == "supplements")!.CategoryId,
                        Name = "Iron Supplement",
                        Slug = "iron-supplement",
                        ShortDescription = "Natural iron boost",
                        FullDescription = "Natural iron supplement for energy and vitality.",
                        KeyBenefits = "Boosts energy|Supports blood health|Improves stamina",
                        Price = 399.99m,
                        StockQuantity = 25,
                        PrimaryImageUrl = "/uploads/products/iron-supplement.jpg",
                        IsActive = true
                    },
                    new Product
                    {
                        CategoryId = categories.FirstOrDefault(c => c.Slug == "herbal-teas")!.CategoryId,
                        Name = "Chamomile Tea",
                        Slug = "chamomile-tea",
                        ShortDescription = "Calming chamomile blend",
                        FullDescription = "Organic chamomile flowers for a peaceful night's sleep.",
                        KeyBenefits = "Promotes sleep|Reduces anxiety|Calming",
                        Price = 259.99m,
                        StockQuantity = 50,
                        PrimaryImageUrl = "/uploads/products/chamomile.jpg",
                        IsActive = true
                    }
                };

                context.Products.AddRange(products);
            }

            context.SaveChanges();
        }
    }
}
