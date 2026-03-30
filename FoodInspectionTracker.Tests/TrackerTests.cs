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

    [Fact]
    public async Task OverdueFollowUpsQuery_ReturnsCorrectItems()
    {
        // Arrange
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

        // Act
        var overdueItems = await db.FollowUps
            .Where(f => f.Status == FollowUpStatus.Open && f.DueDate < DateTime.Today)
            .ToListAsync();

        // Assert
        Assert.Single(overdueItems);
        Assert.Equal(1, overdueItems[0].Id);
    }

    [Fact]
    public async Task EditFollowUp_SetsClosedDate_WhenStatusIsClosed()
    {
        // Arrange
        var db = GetTempDb();
        var followUp = new FollowUp { Id = 1, Status = FollowUpStatus.Open, DueDate = DateTime.Today };
        db.FollowUps.Add(followUp);
        await db.SaveChangesAsync();

        var logger = NullLogger<FollowUpsController>.Instance;
        var controller = new FollowUpsController(db, logger);

        var updatedFollowUp = new FollowUp { Id = 1, Status = FollowUpStatus.Closed, DueDate = DateTime.Today };

        // Act
        await controller.Edit(1, updatedFollowUp);

        // Assert
        var result = await db.FollowUps.FindAsync(1);
        Assert.NotNull(result?.ClosedDate);
        Assert.Equal(DateTime.Today, result?.ClosedDate?.Date);
    }

    [Fact]
    public async Task InspectionsIndex_CountsConsistentWithData()
    {
        // Arrange
        var db = GetTempDb();
        var premises = new Premises { Id = 1, Name = "Test", Town = "TestTown", RiskRating = RiskRating.High };
        db.Premises.Add(premises);
        
        var now = DateTime.Now;
        var startOfMonth = new DateTime(now.Year, now.Month, 1);
        
        db.Inspections.AddRange(new List<Inspection>
        {
            new Inspection { Id = 1, PremisesId = 1, InspectionDate = startOfMonth.AddDays(1), Outcome = InspectionOutcome.Pass },
            new Inspection { Id = 2, PremisesId = 1, InspectionDate = startOfMonth.AddDays(2), Outcome = InspectionOutcome.Fail },
            new Inspection { Id = 3, PremisesId = 1, InspectionDate = startOfMonth.AddMonths(-1), Outcome = InspectionOutcome.Fail } // Last month
        });

        db.FollowUps.Add(new FollowUp { Id = 1, InspectionId = 2, Status = FollowUpStatus.Open, DueDate = DateTime.Today.AddDays(-1) });
        
        await db.SaveChangesAsync();

        var logger = NullLogger<InspectionsController>.Instance;
        var controller = new InspectionsController(db, logger);
        
        // Act
        var result = await controller.Index(null, null, null, null);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<InspectionsIndexViewModel>(viewResult.Model);
        
        Assert.Equal(2, model.InspectionsThisMonth);
        Assert.Equal(1, model.FailedInspectionsThisMonth);
        Assert.Equal(1, model.OverdueFollowUps);
    }

    [Fact]
    public async Task InspectionsController_Details_ReturnsNotFoundForMissingId()
    {
        var db = GetTempDb();
        var logger = NullLogger<InspectionsController>.Instance;
        var controller = new InspectionsController(db, logger);

        var result = await controller.Details(999);

        Assert.IsType<NotFoundResult>(result);
    }
}