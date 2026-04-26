using IsLabApp.Models;

var builder = WebApplication.CreateBuilder(args);


builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

var summaries = new[]
{
    "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
};

app.MapGet("/weatherforecast", () =>
{
    var forecast =  Enumerable.Range(1, 5).Select(index =>
        new WeatherForecast
        (
            DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
            Random.Shared.Next(-20, 55),
            summaries[Random.Shared.Next(summaries.Length)]
        ))
        .ToArray();
    return forecast;
})
.WithName("GetWeatherForecast");


app.MapGet("/health", () => new
{
    status ="ok",
    timestamp = DateTime.UtcNow
});

app.MapGet("/version", (IConfiguration config) => new
{
    name = config["App:Name"],
    version = config["App:Version"]
});


// Хранилище заметок в памяти
var notes = new List<Note>();
var nextId = 1;

// POST /api/notes - создать
app.MapPost("/api/notes", (Note note) =>
{
    if (string.IsNullOrWhiteSpace(note.Title))
        return Results.BadRequest(new { error = "Title is required" });
    
    note.Id = nextId++;
    notes.Add(note);
    return Results.Created($"/api/notes/{note.Id}", note);
});

// GET /api/notes - список
app.MapGet("/api/notes", () => notes);

// GET /api/notes/{id} - одна заметка
app.MapGet("/api/notes/{id}", (int id) =>
{
    var note = notes.FirstOrDefault(n => n.Id == id);
    return note is null ? Results.NotFound() : Results.Ok(note);
});

// DELETE /api/notes/{id} - удалить
app.MapDelete("/api/notes/{id}", (int id) =>
{
    var note = notes.FirstOrDefault(n => n.Id == id);
    if (note is null) return Results.NotFound();
    notes.Remove(note);
    return Results.NoContent();
});

app.MapGet("/db/ping", (IConfiguration config) =>
{
    var connectionString = config.GetConnectionString("Mssql");
    try 
    {
        
        if (string.IsNullOrEmpty(connectionString))
            return Results.BadRequest(new { status = "error", message = "Connection string not found" });
        return Results.Ok(new { status = "ok", message = "Connection string configured", connectionString });
    }
    catch (Exception ex)
    {
        return Results.BadRequest(new { status = "error", message = ex.Message });
    }
});

app.Run();

record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}
