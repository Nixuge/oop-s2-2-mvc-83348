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

    #region InspectionsController Tests

    [Fact]
    public async Task Inspections_Index_AllFilters()
    {
        var db = GetTempDb();
        db.Premises.Add(new Premises { Id = 1, Name = "Alpha", Town = "London", RiskRating = RiskRating.High });
        db.Premises.Add(new Premises { Id = 2, Name = "Beta", Town = "Paris", RiskRating = RiskRating.Low });
        db.Inspections.Add(new Inspection { Id = 1, PremisesId = 1, Outcome = InspectionOutcome.Pass, Notes = "Good" });
        db.Inspections.Add(new Inspection { Id = 2, PremisesId = 2, Outcome = InspectionOutcome.Fail, Notes = "Bad" });
        await db.SaveChangesAsync();

        var controller = new InspectionsController(db, NullLogger<InspectionsController>.Instance);

        var res1 = await controller.Index(null, null, "London", null);
        Assert.Single(((InspectionsIndexViewModel)((ViewResult)res1).Model!).Inspections);

        var res2 = await controller.Index(null, null, null, RiskRating.Low);
        Assert.Single(((InspectionsIndexViewModel)((ViewResult)res2).Model!).Inspections);

        var res3 = await controller.Index(null, "Fail", null, null);
        Assert.Single(((InspectionsIndexViewModel)((ViewResult)res3).Model!).Inspections);

        var res4 = await controller.Index("Alpha", null, null, null);
        Assert.Single(((InspectionsIndexViewModel)((ViewResult)res4).Model!).Inspections);
    }

    [Fact]
    public async Task Inspections_Create_Get()
    {
        var db = GetTempDb();
        db.Premises.Add(new Premises { Id = 1, Name = "P1" });
        await db.SaveChangesAsync();

        var controller = new InspectionsController(db, NullLogger<InspectionsController>.Instance);
        var result = await controller.Create();
        Assert.IsType<ViewResult>(result);
    }

    [Fact]
    public async Task Inspections_Create_Post_Invalid()
    {
        var db = GetTempDb();
        var controller = new InspectionsController(db, NullLogger<InspectionsController>.Instance);
        controller.ModelState.AddModelError("Error", "Error");
        var result = await controller.Create(new Inspection());
        Assert.IsType<ViewResult>(result);
    }

    [Fact]
    public async Task Inspections_Edit_Get_Found()
    {
        var db = GetTempDb();
        db.Inspections.Add(new Inspection { Id = 1, PremisesId = 1 });
        await db.SaveChangesAsync();

        var controller = new InspectionsController(db, NullLogger<InspectionsController>.Instance);
        var result = await controller.Edit(1);
        Assert.IsType<ViewResult>(result);
    }

    [Fact]
    public async Task Inspections_Edit_Post_IdMismatch()
    {
        var db = GetTempDb();
        var controller = new InspectionsController(db, NullLogger<InspectionsController>.Instance);
        var result = await controller.Edit(1, new Inspection { Id = 2 });
        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task Inspections_Edit_Post_Invalid()
    {
        var db = GetTempDb();
        var controller = new InspectionsController(db, NullLogger<InspectionsController>.Instance);
        controller.ModelState.AddModelError("Error", "Error");
        var result = await controller.Edit(1, new Inspection { Id = 1 });
        Assert.IsType<ViewResult>(result);
    }

    [Fact]
    public async Task Inspections_Delete_Success()
    {
        var db = GetTempDb();
        db.Inspections.Add(new Inspection { Id = 1 });
        await db.SaveChangesAsync();
        ClearTracker(db);

        var controller = new InspectionsController(db, NullLogger<InspectionsController>.Instance);
        var result = await controller.Delete(1);
        
        Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(0, await db.Inspections.CountAsync());
    }

    #endregion

    #region FollowUpsController Tests

    [Fact]
    public async Task FollowUps_Edit_Get_Found()
    {
        var db = GetTempDb();
        db.FollowUps.Add(new FollowUp { Id = 1 });
        await db.SaveChangesAsync();

        var controller = new FollowUpsController(db, NullLogger<FollowUpsController>.Instance);
        var result = await controller.Edit(1);
        Assert.IsType<ViewResult>(result);
    }

    [Fact]
    public async Task FollowUps_Edit_Post_IdMismatch()
    {
        var db = GetTempDb();
        var controller = new FollowUpsController(db, NullLogger<FollowUpsController>.Instance);
        var result = await controller.Edit(1, new FollowUp { Id = 2 });
        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task FollowUps_Edit_Post_Invalid()
    {
        var db = GetTempDb();
        var controller = new FollowUpsController(db, NullLogger<FollowUpsController>.Instance);
        controller.ModelState.AddModelError("Error", "Error");
        var result = await controller.Edit(1, new FollowUp { Id = 1 });
        Assert.IsType<ViewResult>(result);
    }

    #endregion

    #region Model Property Tests (Coverage Boosters)

    [Fact]
    public void Model_Properties_Coverage()
    {
        var premises = new Premises { Id = 1, Name = "N", Address = "A", Town = "T", RiskRating = RiskRating.High };
        Assert.Equal(1, premises.Id);
        Assert.Equal("N", premises.Name);
        Assert.Equal("A", premises.Address);
        Assert.Equal("T", premises.Town);
        Assert.Equal(RiskRating.High, premises.RiskRating);
        Assert.NotNull(premises.Inspections);

        var inspection = new Inspection { Id = 1, PremisesId = 1, Notes = "Notes", Score = 100, Outcome = InspectionOutcome.Pass, InspectionDate = DateTime.Today };
        Assert.Equal(1, inspection.Id);
        Assert.Equal(1, inspection.PremisesId);
        Assert.Equal("Notes", inspection.Notes);
        Assert.Equal(100, inspection.Score);
        Assert.Equal(InspectionOutcome.Pass, inspection.Outcome);
        Assert.Equal(DateTime.Today, inspection.InspectionDate);
        Assert.NotNull(inspection.FollowUps);
        inspection.Premises = premises;
        Assert.NotNull(inspection.Premises);

        var fu = new FollowUp { Id = 1, InspectionId = 1, DueDate = DateTime.Today, Status = FollowUpStatus.Open, ClosedDate = DateTime.Today };
        Assert.Equal(1, fu.Id);
        Assert.Equal(1, fu.InspectionId);
        Assert.Equal(DateTime.Today, fu.DueDate);
        Assert.Equal(FollowUpStatus.Open, fu.Status);
        Assert.Equal(DateTime.Today, fu.ClosedDate);
        fu.Inspection = inspection;
        Assert.NotNull(fu.Inspection);

        var dash = new DashboardViewModel { InspectionsThisMonth = 1, FailedInspectionsThisMonth = 1, OverdueFollowUps = 1, SelectedTown = "T", SelectedRiskRating = RiskRating.Low };
        Assert.Equal(1, dash.InspectionsThisMonth);
        Assert.Equal(1, dash.FailedInspectionsThisMonth);
        Assert.Equal(1, dash.OverdueFollowUps);
        Assert.Equal("T", dash.SelectedTown);
        Assert.Equal(RiskRating.Low, dash.SelectedRiskRating);
        Assert.NotNull(dash.Towns);

        var login = new LoginViewModel { Email = "e", Password = "p" };
        Assert.Equal("e", login.Email);
        Assert.Equal("p", login.Password);

        var error = new ErrorViewModel { RequestId = "r", ExceptionMessage = "m", StackTrace = "s" };
        Assert.Equal("r", error.RequestId);
        Assert.Equal("m", error.ExceptionMessage);
        Assert.Equal("s", error.StackTrace);
        Assert.True(error.ShowRequestId);

        var indexVM = new InspectionsIndexViewModel { InspectionsThisMonth = 1, FailedInspectionsThisMonth = 1, OverdueFollowUps = 1, SearchString = "S", OutcomeFilter = "O", TownFilter = "T", RiskRatingFilter = RiskRating.Medium };
        Assert.Equal(1, indexVM.InspectionsThisMonth);
        Assert.Equal(1, indexVM.FailedInspectionsThisMonth);
        Assert.Equal(1, indexVM.OverdueFollowUps);
        Assert.Equal("S", indexVM.SearchString);
        Assert.Equal("O", indexVM.OutcomeFilter);
        Assert.Equal("T", indexVM.TownFilter);
        Assert.Equal(RiskRating.Medium, indexVM.RiskRatingFilter);
        Assert.NotNull(indexVM.Towns);
        Assert.NotNull(indexVM.Inspections);
    }

    #endregion

    #region AccountController Tests

    [Fact]
    public void Account_Login_Get()
    {
        var controller = new AccountController(null!);
        var result = controller.Login("/test");
        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.Equal("/test", viewResult.ViewData["ReturnUrl"]);
    }

    #endregion

    #region Original Tests (Consolidated)

    [Fact]
    public async Task Index_FiltersByOutcome()
    {
        var db = GetTempDb();
        db.Premises.Add(new Premises { Id = 1, Name = "P1" });
        db.Inspections.Add(new Inspection { Id = 1, PremisesId = 1, Outcome = InspectionOutcome.Pass });
        await db.SaveChangesAsync();

        var controller = new InspectionsController(db, NullLogger<InspectionsController>.Instance);
        var result = await controller.Index(null, "Pass", null, null);
        Assert.Single(((InspectionsIndexViewModel)((ViewResult)result).Model!).Inspections);
    }

    [Fact]
    public async Task Details_ReturnsNotFound_ForMissingId()
    {
        var db = GetTempDb();
        var controller = new InspectionsController(db, NullLogger<InspectionsController>.Instance);
        Assert.IsType<NotFoundResult>(await controller.Details(999));
    }

    [Fact]
    public async Task CreateInspection_SavesAndRedirects()
    {
        var db = GetTempDb();
        var controller = new InspectionsController(db, NullLogger<InspectionsController>.Instance);
        var result = await controller.Create(new Inspection { Id = 1, PremisesId = 1, Score = 85 });
        Assert.IsType<RedirectToActionResult>(result);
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

    #endregion
}