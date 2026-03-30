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
    public async Task Index_FiltersBySearchString()
    {
        var db = GetTempDb();
        db.Premises.Add(new Premises { Id = 1, Name = "UniqueName", Town = "T1" });
        db.Inspections.Add(new Inspection { Id = 1, PremisesId = 1, Notes = "Some random note" });
        await db.SaveChangesAsync();

        var controller = new InspectionsController(db, NullLogger<InspectionsController>.Instance);
        var result = await controller.Index("Unique", null, null, null);

        var model = Assert.IsType<InspectionsIndexViewModel>(((ViewResult)result).Model);
        Assert.Single(model.Inspections);
    }

    [Fact]
    public async Task Index_FiltersByOutcome()
    {
        var db = GetTempDb();
        db.Premises.Add(new Premises { Id = 1, Name = "P1" });
        db.Inspections.Add(new Inspection { Id = 1, PremisesId = 1, Outcome = InspectionOutcome.Pass });
        db.Inspections.Add(new Inspection { Id = 2, PremisesId = 1, Outcome = InspectionOutcome.Fail });
        await db.SaveChangesAsync();

        var controller = new InspectionsController(db, NullLogger<InspectionsController>.Instance);
        var result = await controller.Index(null, "Pass", null, null);

        var model = Assert.IsType<InspectionsIndexViewModel>(((ViewResult)result).Model);
        Assert.Single(model.Inspections);
        Assert.Equal(InspectionOutcome.Pass, model.Inspections[0].Outcome);
    }

    [Fact]
    public async Task Details_ReturnsNotFound_ForNullOrMissingId()
    {
        var db = GetTempDb();
        var controller = new InspectionsController(db, NullLogger<InspectionsController>.Instance);
        Assert.IsType<NotFoundResult>(await controller.Details(null));
        Assert.IsType<NotFoundResult>(await controller.Details(999));
    }

    [Fact]
    public async Task CreateInspection_SavesAndRedirects()
    {
        var db = GetTempDb();
        var controller = new InspectionsController(db, NullLogger<InspectionsController>.Instance);
        var result = await controller.Create(new Inspection { Id = 1, PremisesId = 1, Score = 85 });
        Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(1, await db.Inspections.CountAsync());
    }

    [Fact]
    public async Task EditInspection_UpdatesAndRedirects()
    {
        var db = GetTempDb();
        db.Inspections.Add(new Inspection { Id = 1, PremisesId = 1, Score = 50 });
        await db.SaveChangesAsync();
        ClearTracker(db);

        var controller = new InspectionsController(db, NullLogger<InspectionsController>.Instance);
        var result = await controller.Edit(1, new Inspection { Id = 1, PremisesId = 1, Score = 90 });

        Assert.IsType<RedirectToActionResult>(result);
        var saved = await db.Inspections.FindAsync(1);
        Assert.Equal(90, saved?.Score);
    }

    [Fact]
    public async Task DeleteInspection_DeletesRecord()
    {
        var db = GetTempDb();
        db.Inspections.Add(new Inspection { Id = 1, PremisesId = 1 });
        await db.SaveChangesAsync();
        ClearTracker(db);

        var controller = new InspectionsController(db, NullLogger<InspectionsController>.Instance);
        await controller.Delete(1);
        Assert.Equal(0, await db.Inspections.CountAsync());
    }

    [Fact]
    public async Task FollowUpCreate_Post_WarningLogCase()
    {
        var db = GetTempDb();
        db.Inspections.Add(new Inspection { Id = 1, InspectionDate = DateTime.Today.AddDays(1) });
        await db.SaveChangesAsync();
        
        var controller = new FollowUpsController(db, NullLogger<FollowUpsController>.Instance);
        var result = await controller.Create(new FollowUp { InspectionId = 1, DueDate = DateTime.Today });
        Assert.IsType<RedirectToActionResult>(result);
    }

    [Fact]
    public async Task EditFollowUp_SetsClosedDate()
    {
        var db = GetTempDb();
        db.FollowUps.Add(new FollowUp { Id = 1, InspectionId = 1, Status = FollowUpStatus.Open });
        await db.SaveChangesAsync();
        ClearTracker(db);

        var controller = new FollowUpsController(db, NullLogger<FollowUpsController>.Instance);
        await controller.Edit(1, new FollowUp { Id = 1, InspectionId = 1, Status = FollowUpStatus.Closed });

        var saved = await db.FollowUps.FindAsync(1);
        Assert.NotNull(saved?.ClosedDate);
    }

    [Fact]
    public void Error_ReturnsViewWithModel()
    {
        var controller = new ErrorController(NullLogger<ErrorController>.Instance);
        controller.ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() };
        var result = controller.Error();
        Assert.IsType<ViewResult>(result);
    }

    [Fact]
    public void ThrowError_ThrowsException()
    {
        var controller = new InspectionsController(GetTempDb(), NullLogger<InspectionsController>.Instance);
        Assert.Throws<Exception>(() => controller.ThrowError());
    }

    [Fact]
    public async Task InspectionsIndex_StatsConsistency()
    {
        var db = GetTempDb();
        db.Premises.Add(new Premises { Id = 1, Town = "TownX" });
        db.Inspections.Add(new Inspection { Id = 1, PremisesId = 1, InspectionDate = DateTime.Today, Outcome = InspectionOutcome.Fail });
        db.FollowUps.Add(new FollowUp { Id = 1, InspectionId = 1, Status = FollowUpStatus.Open, DueDate = DateTime.Today.AddDays(-1) });
        await db.SaveChangesAsync();

        var controller = new InspectionsController(db, NullLogger<InspectionsController>.Instance);
        var result = await controller.Index(null, null, null, null);
        var model = Assert.IsType<InspectionsIndexViewModel>(((ViewResult)result).Model);

        Assert.Equal(1, model.InspectionsThisMonth);
        Assert.Equal(1, model.FailedInspectionsThisMonth);
        Assert.Equal(1, model.OverdueFollowUps);
    }

    [Fact]
    public async Task Details_ReturnsViewWithCorrectModel()
    {
        var db = GetTempDb();
        db.Premises.Add(new Premises { Id = 1, Name = "P1" });
        db.Inspections.Add(new Inspection { Id = 1, PremisesId = 1 });
        await db.SaveChangesAsync();

        var controller = new InspectionsController(db, NullLogger<InspectionsController>.Instance);
        var result = await controller.Details(1);
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<Inspection>(viewResult.Model);
        Assert.Equal(1, model.Id);
    }
}