using Bogus;
using FoodInspectionTracker.Domain.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FoodInspectionTracker.MVC.Data;

public static class DbInitializer
{
    public static async Task SeedDataAsync(AppDbContext db, UserManager<IdentityUser> userManager, RoleManager<IdentityRole> roleManager) {
        string[] roles = { "Admin", "Inspector", "Viewer" };
        foreach (var role in roles) {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }
        
        if (await userManager.FindByEmailAsync("admin@nixuge.me") == null) {
            var adminUser = new IdentityUser { UserName = "admin@nixuge.me", Email = "admin@nixuge.me" };
            await userManager.CreateAsync(adminUser, "Securite2026!");
            await userManager.AddToRoleAsync(adminUser, "Admin");
        }

        if (await userManager.FindByEmailAsync("inspector@nixuge.me") == null) {
            var inspectorUser = new IdentityUser { UserName = "inspector@nixuge.me", Email = "inspector@nixuge.me" };
            await userManager.CreateAsync(inspectorUser, "Securite2026!");
            await userManager.AddToRoleAsync(inspectorUser, "Inspector");
        }

        if (await userManager.FindByEmailAsync("viewer@nixuge.me") == null) {
            var viewerUser = new IdentityUser { UserName = "viewer@nixuge.me", Email = "viewer@nixuge.me" };
            await userManager.CreateAsync(viewerUser, "Securite2026!");
            await userManager.AddToRoleAsync(viewerUser, "Viewer");
        }

        if (!db.Premises.Any()) {
            var towns = new[] { "Springfield", "Shelbyville", "Ogdenville" };
            var premisesFaker = new Faker<Premises>()
                .RuleFor(p => p.Name, f => f.Company.CompanyName())
                .RuleFor(p => p.Address, f => f.Address.StreetAddress())
                .RuleFor(p => p.Town, f => f.PickRandom(towns))
                .RuleFor(p => p.RiskRating, f => f.PickRandom<RiskRating>());

            db.Premises.AddRange(premisesFaker.Generate(12));
            await db.SaveChangesAsync();
        }

        if (!db.Inspections.Any()) {
            var premisesList = await db.Premises.ToListAsync();

            var inspectionFaker = new Faker<Inspection>()
                .RuleFor(i => i.PremisesId, f => f.PickRandom(premisesList).Id)
                .RuleFor(i => i.InspectionDate, f => f.Date.Past(1))
                .RuleFor(i => i.Score, f => f.Random.Int(0, 100))
                .RuleFor(i => i.Outcome, (f, i) => i.Score >= 50 ? InspectionOutcome.Pass : InspectionOutcome.Fail) 
                .RuleFor(i => i.Notes, f => f.Lorem.Sentence(5));

            db.Inspections.AddRange(inspectionFaker.Generate(25));
            await db.SaveChangesAsync();
        }

        if (!db.FollowUps.Any()) {
            var inspections = await db.Inspections.Take(10).ToListAsync();
            var followUps = new List<FollowUp>();

            for (int i = 0; i < 10; i++) {
                var inspection = inspections[i];
                var followUp = new FollowUp { InspectionId = inspection.Id };

                int state = i % 3; 

                if (state == 0) { 
                    followUp.DueDate = DateTime.Now.AddDays(-10);
                    followUp.Status = FollowUpStatus.Closed;
                    followUp.ClosedDate = DateTime.Now.AddDays(-2);
                } else if (state == 1) {
                    followUp.DueDate = DateTime.Now.AddDays(-5);
                    followUp.Status = FollowUpStatus.Open;
                    followUp.ClosedDate = null;
                } else { 
                    followUp.DueDate = DateTime.Now.AddDays(14);
                    followUp.Status = FollowUpStatus.Open;
                    followUp.ClosedDate = null;
                }

                followUps.Add(followUp);
            }

            db.FollowUps.AddRange(followUps);
            await db.SaveChangesAsync();
        }
    }
}