using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using SchoolMonitor.Data;
using SchoolMonitor.Data.Entities;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login"; 
        options.AccessDeniedPath = "/Account/AccessDenied"; 
    });

builder.Services.AddAuthorization();
builder.Services.AddControllersWithViews();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication(); 
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

      db.Database.Migrate();

        if (!db.Users.Any())
    {
                var admin = new User
        {
            FullName = "Администратор",
            Login = "admin",
            PasswordHash = "temp",
            Role = "Admin"
        };

        var teacherUser = new User
        {
            FullName = "Иванова Мария Петровна",
            Login = "teacher1",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("teacher123"),
            Role = "Teacher"
        };

        db.Users.Add(admin);
        db.Users.Add(teacherUser);
        db.SaveChanges(); 

               var teacher = new Teacher { UserId = teacherUser.Id };
        db.Teachers.Add(teacher);
        db.SaveChanges(); 

                var cls = new SchoolClass
        {
            Name = "7А",
            GradeLevel = 7,
            ClassTeacherId = teacher.Id
        };
        db.SchoolClasses.Add(cls);

     
        var math = new Subject { Name = "Математика" };
        db.Subjects.Add(math);
        db.SaveChanges(); 

                db.TeacherSubjectClasses.Add(new TeacherSubjectClass
        {
            TeacherId = teacher.Id,
            SubjectId = math.Id,
            SchoolClassId = cls.Id
        });

               db.Periods.Add(new Period
        {
            Name = "1 четверть",
            StartDate = new DateTime(2026, 9, 1),
            EndDate = new DateTime(2026, 10, 25)
        });

        db.SaveChanges(); 
    }
}

app.Run();