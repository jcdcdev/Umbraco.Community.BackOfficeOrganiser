using Microsoft.Extensions.Logging;
using Moq;
using Umbraco.Cms.Core.Models;
using Umbraco.Community.BackOfficeOrganiser.Core.OrganiseActions;

namespace Umbraco.Community.BackOfficeOrganiser.Tests;

internal static class TestHelpers
{
    public static EntityContainer CreateContainer(int id, string name, int parentId = -1, Guid? key = null) =>
        new(Umbraco.Cms.Core.Constants.ObjectTypes.DocumentType)
        {
            Id = id,
            Key = key ?? Guid.NewGuid(),
            Name = name,
            ParentId = parentId
        };

    public static Mock<IContentType> CreateContentType(
        int id = 1,
        bool isElement = false,
        IEnumerable<ITemplate>? allowedTemplates = null,
        string alias = "testContentType")
    {
        var contentType = new Mock<IContentType>();
        contentType.SetupGet(x => x.Id).Returns(id);
        contentType.SetupGet(x => x.Key).Returns(Guid.NewGuid());
        contentType.SetupGet(x => x.Alias).Returns(alias);
        contentType.SetupGet(x => x.IsElement).Returns(isElement);
        contentType.SetupGet(x => x.AllowedTemplates).Returns(allowedTemplates?.ToList());
        return contentType;
    }

    public static Mock<IMediaType> CreateMediaType(
        int id = 1,
        bool isElement = false,
        string alias = "testMediaType")
    {
        var mediaType = new Mock<IMediaType>();
        mediaType.SetupGet(x => x.Id).Returns(id);
        mediaType.SetupGet(x => x.Key).Returns(Guid.NewGuid());
        mediaType.SetupGet(x => x.Alias).Returns(alias);
        mediaType.SetupGet(x => x.IsElement).Returns(isElement);
        return mediaType;
    }

    public static Mock<IMemberType> CreateMemberType(
        int id = 1,
        bool isElement = false,
        IEnumerable<int>? compositionIds = null,
        string alias = "testMemberType")
    {
        var memberType = new Mock<IMemberType>();
        memberType.SetupGet(x => x.Id).Returns(id);
        memberType.SetupGet(x => x.Key).Returns(Guid.NewGuid());
        memberType.SetupGet(x => x.Alias).Returns(alias);
        memberType.SetupGet(x => x.IsElement).Returns(isElement);
        memberType.Setup(x => x.CompositionIds()).Returns(compositionIds ?? []);
        return memberType;
    }

    public static Mock<IDataType> CreateDataType(
        int id = 1,
        string editorAlias = "Umbraco.TextBox",
        Guid? key = null,
        string name = "Test Data Type")
    {
        var dataType = new Mock<IDataType>();
        dataType.SetupGet(x => x.Id).Returns(id);
        dataType.SetupGet(x => x.Key).Returns(key ?? Guid.NewGuid());
        dataType.SetupGet(x => x.Name).Returns(name);
        dataType.SetupGet(x => x.EditorAlias).Returns(editorAlias);
        return dataType;
    }

    public static Mock<ITemplate> CreateTemplate(int id = 1, string alias = "testTemplate")
    {
        var template = new Mock<ITemplate>();
        template.SetupGet(x => x.Id).Returns(id);
        template.SetupGet(x => x.Alias).Returns(alias);
        return template;
    }
}

internal sealed class RecordingLogger<T> : ILogger<T>
{
    public List<(LogLevel Level, string Message)> Entries { get; } = [];

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        Entries.Add((logLevel, formatter(state, exception)));
    }
}
