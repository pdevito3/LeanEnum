using System;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace LeanEnum.ModelBinding.UnitTests;

public sealed class SmartEnumModelBinderTests : IAsyncLifetime
{
    private readonly WebApplication _app;
    private readonly HttpClient _client = new();

    public SmartEnumModelBinderTests()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        builder.Services
            .AddControllers(options => options.ModelBinderProviders.Insert(0, new SmartEnumBinderProvider()))
            .ConfigureApplicationPartManager(parts => parts.ApplicationParts.Add(new AssemblyPart(typeof(ColorController).Assembly)));
        _app = builder.Build();
        _app.MapControllers();
    }

    public async Task InitializeAsync()
    {
        await _app.StartAsync();
        _client.BaseAddress = new Uri(_app.Urls.Single());
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _app.DisposeAsync();
    }

    [Theory]
    [InlineData("color/query?color=Red", "#F00")]
    [InlineData("color/query?color=rED", "#F00")]
    [InlineData("color/query?color=", "none")]
    [InlineData("color/query", "none")]
    [InlineData("color/route/Blue", "#00F")]
    [InlineData("color/shape?shape=Circle", "0")]
    [InlineData("color/text?text=Red", "Red")]
    public async Task BindsName(string url, string expected)
    {
        var result = await _client.GetStringAsync(url);

        result.Should().Be(expected);
    }
}

[Route("color")]
public sealed class ColorController : ControllerBase
{
    [HttpGet("query")]
    public string Query(Color? color) => color?.Value ?? "none";

    [HttpGet("route/{color}")]
    public string FromRoute(Color color) => color.Value;

    [HttpGet("shape")]
    public string AbstractEnum(Shape shape) => shape.Corners.ToString();

    [HttpGet("text")]
    public string Text(string text) => text;
}

public sealed class Color : SmartEnum<Color, string>
{
    public static readonly Color Red = new("Red", "#F00");
    public static readonly Color Blue = new("Blue", "#00F");

    private Color(string name, string value) : base(name, value)
    {
    }
}

public abstract class Shape : SmartEnum<Shape>
{
    public static readonly Shape Circle = new CircleShape();

    private Shape(string name, int value) : base(name, value)
    {
    }

    public abstract int Corners { get; }

    private sealed class CircleShape : Shape
    {
        public CircleShape() : base("Circle", 1)
        {
        }

        public override int Corners => 0;
    }
}
