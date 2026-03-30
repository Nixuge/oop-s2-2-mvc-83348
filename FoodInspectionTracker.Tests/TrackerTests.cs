using FoodInspectionTracker.Domain.Models;
using FoodInspectionTracker.MVC.Controllers;
using FoodInspectionTracker.MVC.Data;
using FoodInspectionTracker.MVC.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using System.Security.Claims;
using Xunit;

namespace FoodInspectionTracker.Tests;

public class TrackerTests
{
    private static AppDbContext GetTempDb()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }

    private static void ClearTracker(AppDbContext db)
    {
        foreach (var entry in db.ChangeTracker.Entries().ToList())
        {
            entry.State = EntityState.Detached;
        }
    }

    [Fact]
    public async Task OverdueFollowUpsQuery_ReturnsCorrectItems()
    {
        var db = GetTempDb();
        var inspection = new Inspection { Id = 1, InspectionDate = DateTime.Today.AddDays(-20) };
        db.Inspections.Add(inspection);
        db.FollowUps.AddRange(new List<FollowUp>
        {
            new FollowUp { Id = 1, InspectionId = 1, DueDate = DateTime.Today.AddDays(-5), Status = FollowUpStatus.Open }, // Overdue
            new FollowUp { Id = 2, InspectionId = 1, DueDate = DateTime.Today.AddDays(5), Status = FollowUpStatus.Open },  // Not Overdue
            new FollowUp { Id = 3, InspectionId = 1, DueDate = DateTime.Today.AddDays(-10), Status = FollowUpStatus.Closed, ClosedDate = DateTime.Today } // Closed
        });
        await db.SaveChangesAsync();

        var overdueItems = await db.FollowUps
            .Where(f => f.Status == FollowUpStatus.Open && f.DueDate < DateTime.Today)
            .ToListAsync();

        Assert.Single(overdueItems);
        Assert.Equal(1, overdueItems[0].Id);
    }

    [Fact]
    public async Task CreateInspection_SavesToDatabase()
    {
        var db = GetTempDb();
        db.Premises.Add(new Premises { Id = 1, Name = "Test Premises" });
        await db.SaveChangesAsync();
        ClearTracker(db);

        var controller = new InspectionsController(db, NullLogger<InspectionsController>.Instance);
        var inspection = new Inspection { PremisesId = 1, InspectionDate = DateTime.Today, Score = 80, Outcome = InspectionOutcome.Pass };

        await controller.Create(inspection);

        Assert.Equal(1, await db.Inspections.CountAsync());
        var saved = await db.Inspections.FirstAsync();
        Assert.Equal(80, saved.Score);
    }

    [Fact]
    public async Task EditInspection_UpdatesExistingRecord()
    {
        var db = GetTempDb();
        db.Inspections.Add(new Inspection { Id = 1, PremisesId = 1, Score = 50 });
        await db.SaveChangesAsync();
        ClearTracker(db);

        var controller = new InspectionsController(db, NullLogger<InspectionsController>.Instance);
        var updated = new Inspection { Id = 1, PremisesId = 1, Score = 95, Outcome = InspectionOutcome.Pass };

        await controller.Edit(1, updated);

        var saved = await db.Inspections.FindAsync(1);
        Assert.Equal(95, saved?.Score);
    }

    [Fact]
    public async Task CreateFollowUp_SavesToDatabase()
    {
        var db = GetTempDb();
        db.Inspections.Add(new Inspection { Id = 1, InspectionDate = DateTime.Today });
        await db.SaveChangesAsync();
        ClearTracker(db);

        var controller = new FollowUpsController(db, NullLogger<FollowUpsController>.Instance);
        var followUp = new FollowUp { InspectionId = 1, DueDate = DateTime.Today.AddDays(7), Status = FollowUpStatus.Open };

        await controller.Create(followUp);

        Assert.Equal(1, await db.FollowUps.CountAsync());
    }

    [Fact]
    public async Task EditFollowUp_SetsClosedDate_WhenStatusIsClosed()
    {
        var db = GetTempDb();
        db.FollowUps.Add(new FollowUp { Id = 1, InspectionId = 1, Status = FollowUpStatus.Open, DueDate = DateTime.Today });
        await db.SaveChangesAsync();
        ClearTracker(db);

        var controller = new FollowUpsController(db, NullLogger<FollowUpsController>.Instance);
        var updatedFollowUp = new FollowUp { Id = 1, InspectionId = 1, Status = FollowUpStatus.Closed, DueDate = DateTime.Today };

        await controller.Edit(1, updatedFollowUp);

        var result = await db.FollowUps.FindAsync(1);
        Assert.NotNull(result?.ClosedDate);
        Assert.Equal(DateTime.Today.Date, result?.ClosedDate?.Date);
    }

    [Fact]
    public async Task InspectionsIndex_CountsConsistentWithData()
    {
        var db = GetTempDb();
        var premises = new Premises { Id = 1, Name = "Test", Town = "TestTown", RiskRating = RiskRating.High };
        db.Premises.Add(premises);
        
        var now = DateTime.Now;
        var startOfMonth = new DateTime(now.Year, now.Month, 1);
        
        db.Inspections.AddRange(new List<Inspection>
        {
            new Inspection { Id = 1, PremisesId = 1, InspectionDate = startOfMonth.AddDays(1), Outcome = InspectionOutcome.Pass },
            new Inspection { Id = 2, PremisesId = 1, InspectionDate = startOfMonth.AddDays(2), Outcome = InspectionOutcome.Fail },
        });

        db.FollowUps.Add(new FollowUp { Id = 1, InspectionId = 2, Status = FollowUpStatus.Open, DueDate = DateTime.Today.AddDays(-1) });
        await db.SaveChangesAsync();

        var controller = new InspectionsController(db, NullLogger<InspectionsController>.Instance);
        
        var result = await controller.Index(null, null, null, null);

        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<InspectionsIndexViewModel>(viewResult.Model);
        
        Assert.Equal(2, model.InspectionsThisMonth);
        Assert.Equal(1, model.FailedInspectionsThisMonth);
        Assert.Equal(1, model.OverdueFollowUps);
    }

    [Fact]
    public async Task Details_ReturnsInspectionWithFollowUps()
    {
        var db = GetTempDb();
        db.Premises.Add(new Premises { Id = 1, Name = "P1" });
        db.Inspections.Add(new Inspection { Id = 1, PremisesId = 1 });
        db.FollowUps.Add(new FollowUp { Id = 1, InspectionId = 1 });
        await db.SaveChangesAsync();
        ClearTracker(db);

        var controller = new InspectionsController(db, NullLogger<InspectionsController>.Instance);
        
        var result = await controller.Details(1);

        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<Inspection>(viewResult.Model);
        Assert.Equal(1, model.Id);
        Assert.Single(model.FollowUps);
    }

    [Fact]
    public void ThrowError_ThrowsException()
    {
        var db = GetTempDb();
        var controller = new InspectionsController(db, NullLogger<InspectionsController>.Instance);

        Assert.Throws<Exception>(() => controller.ThrowError());
    }
}