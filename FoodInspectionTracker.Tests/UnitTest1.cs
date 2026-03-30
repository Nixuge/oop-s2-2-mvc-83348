using FoodInspectionTracker.Domain.Models;
using FoodInspectionTracker.MVC.Controllers;
using FoodInspectionTracker.MVC.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FoodInspectionTracker.Tests;

public class UnitTest1 {
    private static AppDbContext GetTempDb() {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }
    //
    // [Fact]
    // public async Task CreateMemberSaves() {
    //     var db = GetTempDb();
    //     var controller = new MembersController(db);
    //     var member = new Member { FullName = "Test", Email = "test@test.com" };
    //
    //     await controller.Create(member);
    //
    //     Assert.Equal(1, await db.Members.CountAsync());
    //     Assert.Equal("Test", (await db.Members.FirstAsync()).FullName);
    // }
    //
    // [Fact]
    // public async Task CannotCreateMulitpleLoansOnBook() {
    //     var db = GetTempDb();
    //     db.Books.Add(new Book { Id = 1, Title = "Test Book", IsAvailable = false });
    //     db.Loans.Add(new Loan { BookId = 1, MemberId = 1, ReturnedDate = null });
    //     
    //     await db.SaveChangesAsync();
    //
    //     var controller = new LoansController(db);
    //     var newLoan = new Loan { BookId = 1, MemberId = 2 };
    //     await controller.Create(newLoan);
    //     
    //     Assert.Contains("This book is loaned", controller.ModelState[""]?.Errors[0].ErrorMessage);
    // }
    //
    // [Fact]
    // public async Task MakeBookAvailableAfterReturn() {
    //     var db = GetTempDb();
    //     var book = new Book { Id = 1, Title = "Test Book", IsAvailable = false };
    //     var loan = new Loan { Id = 1, BookId = 1, MemberId = 1, ReturnedDate = null };
    //     db.Books.Add(book);
    //     db.Loans.Add(loan);
    //     await db.SaveChangesAsync();
    //
    //     var controller = new LoansController(db);
    //
    //     await controller.Return(1);
    //
    //     var updatedBook = await db.Books.FindAsync(1);
    //     var updatedLoan = await db.Loans.FindAsync(1);
    //     Assert.True(updatedBook?.IsAvailable);
    //     Assert.NotNull(updatedLoan?.ReturnedDate);
    // }
    //
    // [Fact]
    // public async Task BookSearch() {
    //     var db = GetTempDb();
    //     db.Books.AddRange(new List<Book> {
    //         new Book { Title = "aaaa", Author = "aaaa" },
    //         new Book { Title = "aaaa", Author = "bbbb" },
    //         new Book { Title = "bbbb", Author = "aaaa" },
    //         new Book { Title = "bbbb", Author = "bbbb" }
    //     });
    //     await db.SaveChangesAsync();
    //
    //     var controller = new BooksController(db);
    //     await controller.Index(searchString: "aaaa", "", "");
    //     var model = Assert.IsAssignableFrom<IEnumerable<Book>>(controller.ViewData.Model);
    //     Assert.Equal(3, model.Count());
    // }
    //
    // [Fact]
    // public void OverdueCheck() {
    //     var today = DateTime.Now;
    //     var overdueLoan = new Loan { DueDate = today.AddDays(-5), ReturnedDate = null };
    //     var activeLoan = new Loan { DueDate = today.AddDays(5), ReturnedDate = null };
    //
    //     bool isOverdue = overdueLoan.DueDate < today && overdueLoan.ReturnedDate == null;
    //     bool isActive = activeLoan.DueDate < today && activeLoan.ReturnedDate == null;
    //     Assert.True(isOverdue);
    //     Assert.False(isActive);
    // }
}