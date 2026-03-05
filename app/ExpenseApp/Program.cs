using ExpenseApp.Data;
using ExpenseApp.Services;

var builder = WebApplication.CreateBuilder(args);

// Warn at startup if connection string contains placeholder values
var connStr = builder.Configuration.GetConnectionString("DefaultConnection") ?? "";
if (connStr.Contains("YOUR-SERVER") || connStr.Contains("YOUR-DB") || connStr.Contains("YOUR-CLIENT-ID"))
{
    Console.WriteLine("WARNING: Connection string contains placeholder values. The app will use dummy data until the connection string is configured.");
}

// Add Razor Pages and MVC Controllers
builder.Services.AddRazorPages();
builder.Services.AddControllers();

// Add Swagger/OpenAPI
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "Expense Management API",
        Version = "v1",
        Description = "REST API for the cloud-native Expense Management System"
    });
});

// Register services
builder.Services.AddSingleton<DatabaseContext>();
builder.Services.AddScoped<IExpenseService, ExpenseService>();
builder.Services.AddSingleton<DummyDataService>();

// HttpContextAccessor for accessing request context in services
builder.Services.AddHttpContextAccessor();

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Expense Management API v1");
    c.RoutePrefix = "swagger";
});

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

app.MapRazorPages();
app.MapControllers();

// Redirect root to dashboard
app.MapGet("/", () => Results.Redirect("/Index"));

app.Run();
