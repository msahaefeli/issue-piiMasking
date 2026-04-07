using System.Collections.Generic;
using PiiMaskingFunction.Services;
using Xunit;

namespace PiiMaskingFunction.Tests;

public class PiiMaskingServiceMaskingTests
{
    [Fact]
    public void ApplyMasking_NoEntities_ReturnsOriginalText()
    {
        const string text = "Hello, world!";
        string result = PiiMaskingService.ApplyMasking(text, new List<EntitySpan>());
        Assert.Equal(text, result);
    }

    [Fact]
    public void ApplyMasking_SingleEntity_ReplacesCorrectly()
    {
        const string text = "Contact john@example.com for details.";
        var entities = new List<EntitySpan>
        {
            new EntitySpan(8, 16, "Email")   // "john@example.com"
        };

        string result = PiiMaskingService.ApplyMasking(text, entities);

        Assert.Equal("Contact [Email] for details.", result);
    }

    [Fact]
    public void ApplyMasking_MultipleEntities_ReplacesAllInOrder()
    {
        const string text = "Call 555-1234 or email jane@corp.com.";
        // "555-1234"    offset=5,  length=8  → PhoneNumber
        // "jane@corp.com" offset=23, length=13 → Email
        var entities = new List<EntitySpan>
        {
            new EntitySpan(5, 8, "PhoneNumber"),
            new EntitySpan(23, 13, "Email")
        };

        string result = PiiMaskingService.ApplyMasking(text, entities);

        Assert.Equal("Call [PhoneNumber] or email [Email].", result);
    }

    [Fact]
    public void ApplyMasking_EntitiesOutOfOrder_StillReplacesCorrectly()
    {
        // Provide entities in ascending order – the method must sort them itself.
        const string text = "Name: Alice, email: alice@example.com.";
        // "Alice" offset=6, length=5
        // "alice@example.com" offset=20, length=17
        var entities = new List<EntitySpan>
        {
            new EntitySpan(20, 17, "Email"),
            new EntitySpan(6, 5, "Person")
        };

        string result = PiiMaskingService.ApplyMasking(text, entities);

        Assert.Equal("Name: [Person], email: [Email].", result);
    }

    [Fact]
    public void ApplyMasking_EmptyText_ReturnsEmpty()
    {
        string result = PiiMaskingService.ApplyMasking(string.Empty, new List<EntitySpan>());
        Assert.Equal(string.Empty, result);
    }

    [Fact]
    public void ApplyMasking_SameCategory_ReplacesAll()
    {
        const string text = "Alice called Bob.";
        // "Alice" offset=0, length=5
        // "Bob" offset=13, length=3
        var entities = new List<EntitySpan>
        {
            new EntitySpan(0, 5, "Person"),
            new EntitySpan(13, 3, "Person")
        };

        string result = PiiMaskingService.ApplyMasking(text, entities);

        Assert.Equal("[Person] called [Person].", result);
    }
}
