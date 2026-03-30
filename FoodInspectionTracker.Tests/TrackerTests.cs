using FoodInspectionTracker.Domain.Models;
using FoodInspectionTracker.MVC.Controllers;
using FoodInspectionTracker.MVC.Data;
using FoodInspectionTracker.MVC.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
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

    private static (UserManager<IdentityUser>, RoleManager<IdentityRole>, SignInManager<IdentityUser>) GetIdentityManagers(AppDbContext db, HttpContext context)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddMvc();
        services.AddSingleton<IHttpContextAccessor>(new HttpContextAccessor { HttpContext = context });
        services.AddDbContext<AppDbContext>(opt => opt.UseInMemoryDatabase(Guid.NewGuid().ToString()));
        services.AddIdentity<IdentityUser, IdentityRole>()
            .AddEntityFrameworkStores<AppDbContext>()
            .AddDefaultTokenProviders();
        
        var uniqueScheme = "Scheme_" + Guid.NewGuid().ToString("N");
        services.AddAuthentication(options => {
            options.DefaultScheme = uniqueScheme;
        }).AddCookie(uniqueScheme);

        var serviceProvider = services.BuildServiceProvider();
        context.RequestServices = serviceProvider;

        var userManager = serviceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var signInManager = serviceProvider.GetRequiredService<SignInManager<IdentityUser>>();
        
        return (userManager, roleManager, signInManager);
    }

    private static void ClearTracker(AppDbContext db)
    {
        foreach (var entry in db.ChangeTracker.Entries().ToList())
        {
            entry.State = EntityState.Detached;
        }
    }

    #region ViewModels Coverage

    [Fact]
    public void ModelProperties_Hit_All()
    {
        var login = new LoginViewModel { Email = "test@test.com", Password = "password" };
        Assert.Equal("test@test.com", login.Email);
        Assert.Equal("password", login.Password);

        var error = new ErrorViewModel { RequestId = "123", ExceptionMessage = "Msg", StackTrace = "Trace" };
        Assert.Equal("123", error.RequestId);
        Assert.Equal("Msg", error.ExceptionMessage);
        Assert.Equal("Trace", error.StackTrace);
        Assert.True(error.ShowRequestId);

        var dash = new DashboardViewModel { 
            InspectionsThisMonth = 10, 
            FailedInspectionsThisMonth = 5, 
            OverdueFollowUps = 2,
            SelectedTown = "Town",
            SelectedRiskRating = RiskRating.High,
            Towns = new List<string> { "Town" }
        };
        Assert.Equal(10, dash.InspectionsThisMonth);
        Assert.Equal(5, dash.FailedInspectionsThisMonth);
        Assert.Equal(2, dash.OverdueFollowUps);
        Assert.Equal("Town", dash.SelectedTown);
        Assert.Equal(RiskRating.High, dash.SelectedRiskRating);
        Assert.Single(dash.Towns);

        var indexVM = new InspectionsIndexViewModel {
            InspectionsThisMonth = 1,
            FailedInspectionsThisMonth = 2,
            OverdueFollowUps = 3,
            Inspections = new List<Inspection>(),
            SearchString = "S",
            OutcomeFilter = "O",
            TownFilter = "T",
            RiskRatingFilter = RiskRating.Low,
            Towns = new List<string>()
        };
        Assert.Equal(1, indexVM.InspectionsThisMonth);
        Assert.Equal("S", indexVM.SearchString);
        Assert.NotNull(indexVM.Inspections);
        Assert.NotNull(indexVM.Towns);
    }

    #endregion

    #region InspectionsController Edge Cases

    [Fact]
    public async Task Inspections_Index_NoResults()
    {
        var db = GetTempDb();
        var controller = new InspectionsController(db, NullLogger<InspectionsController>.Instance);
        var result = await controller.Index("NonExistent", "Pass", "NonExistentTown", RiskRating.Low);
        var model = Assert.IsType<InspectionsIndexViewModel>(((ViewResult)result).Model);
        Assert.Empty(model.Inspections);
    }

    [Fact]
    public async Task Inspections_Details_NotFound()
    {
        var db = GetTempDb();
        var controller = new InspectionsController(db, NullLogger<InspectionsController>.Instance);
        Assert.IsType<NotFoundResult>(await controller.Details(null));
        Assert.IsType<NotFoundResult>(await controller.Details(999));
    }

    [Fact]
    public async Task Inspections_Edit_Post_NotFound()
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
        controller.ModelState.AddModelError("E", "E");
        var result = await controller.Edit(1, new Inspection { Id = 1 });
        Assert.IsType<ViewResult>(result);
    }

    [Fact]
    public async Task Inspections_Delete_Get_Redirects()
    {
        var db = GetTempDb();
        var controller = new InspectionsController(db, NullLogger<InspectionsController>.Instance);
        var result = await controller.Delete(999);
        Assert.IsType<RedirectToActionResult>(result);
    }

    #endregion

    #region FollowUpsController Edge Cases

    [Fact]
    public async Task FollowUps_Edit_Get_NotFound()
    {
        var db = GetTempDb();
        var controller = new FollowUpsController(db, NullLogger<FollowUpsController>.Instance);
        Assert.IsType<NotFoundResult>(await controller.Edit(null));
        Assert.IsType<NotFoundResult>(await controller.Edit(999));
    }

    [Fact]
    public async Task FollowUps_Edit_Post_NotFound()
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
        controller.ModelState.AddModelError("E", "E");
        var result = await controller.Edit(1, new FollowUp { Id = 1 });
        Assert.IsType<ViewResult>(result);
    }

    #endregion

    #region Account & Error Controllers

    [Fact]
    public async Task Account_Login_Post_Invalid()
    {
        var context = new DefaultHttpContext();
        var (_, _, sm) = GetIdentityManagers(GetTempDb(), context);
        var controller = new AccountController(sm);
        controller.ModelState.AddModelError("E", "E");
        var result = await controller.Login(new LoginViewModel(), "/");
        Assert.IsType<ViewResult>(result);
    }

    [Fact]
    public async Task Account_Logout_TryCatch()
    {
        var context = new DefaultHttpContext();
        var (_, _, sm) = GetIdentityManagers(GetTempDb(), context);
        var controller = new AccountController(sm);
        controller.ControllerContext = new ControllerContext { HttpContext = context };
        try {
            await controller.Logout();
        } catch { } 
    }

    [Fact]
    public void Error_WithFeature_Hit()
    {
        var controller = new ErrorController(NullLogger<ErrorController>.Instance);
        var context = new DefaultHttpContext();
        var feature = new FakeExceptionHandlerFeature { Error = new Exception("Test") };
        context.Features.Set<IExceptionHandlerFeature>(feature);
        controller.ControllerContext = new ControllerContext { HttpContext = context };

        var result = controller.Error();
        var model = Assert.IsType<ErrorViewModel>(((ViewResult)result).Model);
        Assert.Equal("Test", model.ExceptionMessage);
    }

    private class FakeExceptionHandlerFeature : IExceptionHandlerFeature
    {
        public Exception Error { get; set; } = default!;
    }

    #endregion

    #region Main Workflows Coverage

    [Fact]
    public async Task FullWorkflow_Inspections()
    {
        var db = GetTempDb();
        db.Premises.Add(new Premises { Id = 1, Name = "P1", Town = "T1" });
        await db.SaveChangesAsync();
        ClearTracker(db);

        var controller = new InspectionsController(db, NullLogger<InspectionsController>.Instance);
        
        await controller.Create(new Inspection { Id = 1, PremisesId = 1, Score = 10 });
        Assert.Equal(1, await db.Inspections.CountAsync());
        ClearTracker(db);

        await controller.Edit(1, new Inspection { Id = 1, PremisesId = 1, Score = 20 });
        var updated = await db.Inspections.FindAsync(1);
        Assert.Equal(20, updated!.Score);
        ClearTracker(db);

        var details = await controller.Details(1);
        Assert.IsType<ViewResult>(details);

        await controller.Index("P1", "Fail", "T1", RiskRating.Low);

        await controller.Delete(1);
        Assert.Equal(0, await db.Inspections.CountAsync());
    }

    [Fact]
    public async Task FullWorkflow_FollowUps()
    {
        var db = GetTempDb();
        db.Inspections.Add(new Inspection { Id = 1, InspectionDate = DateTime.Today.AddDays(5) });
        await db.SaveChangesAsync();
        ClearTracker(db);

        var controller = new FollowUpsController(db, NullLogger<FollowUpsController>.Instance);

        await controller.Create(new FollowUp { Id = 1, InspectionId = 1, DueDate = DateTime.Today, Status = FollowUpStatus.Open });
        Assert.Equal(1, await db.FollowUps.CountAsync());
        ClearTracker(db);

        await controller.Edit(1, new FollowUp { Id = 1, InspectionId = 1, Status = FollowUpStatus.Closed });
        var closed = await db.FollowUps.FindAsync(1);
        Assert.Equal(FollowUpStatus.Closed, closed!.Status);
        Assert.NotNull(closed.ClosedDate);
    }

    [Fact]
    public async Task DbInitializer_SeedsAll()
    {
        var db = GetTempDb();
        var context = new DefaultHttpContext();
        var (um, rm, _) = GetIdentityManagers(db, context);
        await DbInitializer.SeedDataAsync(db, um, rm);
        Assert.True(await db.Premises.CountAsync() >= 12);
        Assert.True(await db.Inspections.CountAsync() >= 25);
        Assert.True(await db.FollowUps.CountAsync() >= 10);
    }

    #endregion
}