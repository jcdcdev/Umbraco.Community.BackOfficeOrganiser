using Microsoft.Extensions.Options;
using Moq;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Services;
using Umbraco.Community.BackOfficeOrganiser.Core.Composing;
using Umbraco.Community.BackOfficeOrganiser.Core.Models;
using Umbraco.Community.BackOfficeOrganiser.Core.OrganiseActions;
using Umbraco.Community.BackOfficeOrganiser.Core.Organisers;
using Umbraco.Community.BackOfficeOrganiser.Infrastructure;

namespace Umbraco.Community.BackOfficeOrganiser.Tests;

public class BackofficeOrganiserNotificationHandlerTests
{
    [Fact]
    public async Task HandleAsync_ContentTypeSaved_OrganisesSavedEntityWhenEnabled()
    {
        var fixture = new HandlerFixture();
        var contentType = TestHelpers.CreateContentType();
        fixture.ContentAction.Setup(x => x.CanMove(contentType.Object, fixture.ContentTypes.Object)).Returns(true);
        fixture.ContentAction.Setup(x => x.MoveAsync(contentType.Object, fixture.ContentTypes.Object)).Returns(Task.CompletedTask);

        await fixture.Handler.HandleAsync(new ContentTypeSavedNotification([contentType.Object], new EventMessages()), CancellationToken.None);

        fixture.ContentAction.Verify(x => x.MoveAsync(contentType.Object, fixture.ContentTypes.Object), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_ContentTypeSaved_DoesNothingWhenDisabled()
    {
        var fixture = new HandlerFixture();
        fixture.Settings.ContentTypes.OrganiseOnSave = false;
        var contentType = TestHelpers.CreateContentType();
        fixture.ContentAction.Setup(x => x.CanMove(contentType.Object, fixture.ContentTypes.Object)).Returns(true);

        await fixture.Handler.HandleAsync(new ContentTypeSavedNotification([contentType.Object], new EventMessages()), CancellationToken.None);

        fixture.ContentAction.Verify(x => x.MoveAsync(It.IsAny<IContentType>(), It.IsAny<IContentTypeService>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_MediaTypeSaved_OrganisesSavedEntityWhenEnabled()
    {
        var fixture = new HandlerFixture();
        var mediaType = TestHelpers.CreateMediaType();
        fixture.MediaAction.Setup(x => x.CanMove(mediaType.Object, fixture.MediaTypes.Object)).Returns(true);
        fixture.MediaAction.Setup(x => x.MoveAsync(mediaType.Object, fixture.MediaTypes.Object)).Returns(Task.CompletedTask);

        await fixture.Handler.HandleAsync(new MediaTypeSavedNotification([mediaType.Object], new EventMessages()), CancellationToken.None);

        fixture.MediaAction.Verify(x => x.MoveAsync(mediaType.Object, fixture.MediaTypes.Object), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_MemberTypeSaved_OrganisesSavedEntityWhenEnabled()
    {
        var fixture = new HandlerFixture();
        var memberType = TestHelpers.CreateMemberType();
        fixture.MemberAction.Setup(x => x.CanMove(memberType.Object, fixture.MemberTypes.Object)).Returns(true);
        fixture.MemberAction.Setup(x => x.MoveAsync(memberType.Object, fixture.MemberTypes.Object)).Returns(Task.CompletedTask);

        await fixture.Handler.HandleAsync(new MemberTypeSavedNotification([memberType.Object], new EventMessages()), CancellationToken.None);

        fixture.MemberAction.Verify(x => x.MoveAsync(memberType.Object, fixture.MemberTypes.Object), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_DataTypeSaved_OrganisesSavedEntityWhenEnabled()
    {
        var fixture = new HandlerFixture();
        var dataType = TestHelpers.CreateDataType();
        fixture.DataAction.Setup(x => x.CanMove(dataType.Object, fixture.DataTypes.Object, fixture.DataTypeContainers.Object)).Returns(true);
        fixture.DataAction.Setup(x => x.MoveAsync(dataType.Object, fixture.DataTypes.Object, fixture.DataTypeContainers.Object)).Returns(Task.CompletedTask);

        await fixture.Handler.HandleAsync(new DataTypeSavedNotification([dataType.Object], new EventMessages()), CancellationToken.None);

        fixture.DataAction.Verify(x => x.MoveAsync(dataType.Object, fixture.DataTypes.Object, fixture.DataTypeContainers.Object), Times.Once);
    }


    [Fact]
    public async Task HandleAsync_MediaTypeSaved_DoesNothingWhenDisabled()
    {
        var fixture = new HandlerFixture();
        fixture.Settings.MediaTypes.OrganiseOnSave = false;
        var mediaType = TestHelpers.CreateMediaType();
        fixture.MediaAction.Setup(x => x.CanMove(mediaType.Object, fixture.MediaTypes.Object)).Returns(true);

        await fixture.Handler.HandleAsync(new MediaTypeSavedNotification([mediaType.Object], new EventMessages()), CancellationToken.None);

        fixture.MediaAction.Verify(x => x.MoveAsync(It.IsAny<IMediaType>(), It.IsAny<IMediaTypeService>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_MemberTypeSaved_DoesNothingWhenDisabled()
    {
        var fixture = new HandlerFixture();
        fixture.Settings.MemberTypes.OrganiseOnSave = false;
        var memberType = TestHelpers.CreateMemberType();
        fixture.MemberAction.Setup(x => x.CanMove(memberType.Object, fixture.MemberTypes.Object)).Returns(true);

        await fixture.Handler.HandleAsync(new MemberTypeSavedNotification([memberType.Object], new EventMessages()), CancellationToken.None);

        fixture.MemberAction.Verify(x => x.MoveAsync(It.IsAny<IMemberType>(), It.IsAny<IMemberTypeService>()), Times.Never);
    }

    [Fact]
    public async Task HandleAsync_DataTypeSaved_DoesNothingWhenDisabled()
    {
        var fixture = new HandlerFixture();
        fixture.Settings.DataTypes.OrganiseOnSave = false;
        var dataType = TestHelpers.CreateDataType();
        fixture.DataAction.Setup(x => x.CanMove(dataType.Object, fixture.DataTypes.Object, fixture.DataTypeContainers.Object)).Returns(true);

        await fixture.Handler.HandleAsync(new DataTypeSavedNotification([dataType.Object], new EventMessages()), CancellationToken.None);

        fixture.DataAction.Verify(x => x.MoveAsync(It.IsAny<IDataType>(), It.IsAny<IDataTypeService>(), It.IsAny<IDataTypeContainerService>()), Times.Never);
    }

    private sealed class HandlerFixture
    {
        public HandlerFixture()
        {
            Handler = new BackofficeOrganiserNotificationHandler(
                new DataTypeOrganiser(
                    new RecordingLogger<DataTypeOrganiser>(),
                    DataTypes.Object,
                    DataTypeContainers.Object,
                    new DataTypeOrganiseActionCollection(() => [DataAction.Object])),
                new ContentTypeOrganiser(
                    new RecordingLogger<ContentTypeOrganiser>(),
                    ContentTypes.Object,
                    new ContentTypeOrganiseActionCollection(() => [ContentAction.Object])),
                new MediaTypeOrganiser(
                    new RecordingLogger<MediaTypeOrganiser>(),
                    MediaTypes.Object,
                    new MediaTypeOrganiseActionCollection(() => [MediaAction.Object])),
                new MemberTypeOrganiser(
                    new RecordingLogger<MemberTypeOrganiser>(),
                    MemberTypes.Object,
                    new MemberTypeOrganiseActionCollection(() => [MemberAction.Object])),
                Microsoft.Extensions.Options.Options.Create(Settings));
        }

        public BackOfficeOrganiserOptions Settings { get; } = new();
        public Mock<IContentTypeService> ContentTypes { get; } = new();
        public Mock<IMediaTypeService> MediaTypes { get; } = new();
        public Mock<IMemberTypeService> MemberTypes { get; } = new();
        public Mock<IDataTypeService> DataTypes { get; } = new();
        public Mock<IDataTypeContainerService> DataTypeContainers { get; } = new();
        public Mock<IContentTypeOrganiseAction> ContentAction { get; } = new();
        public Mock<IMediaTypeOrganiseAction> MediaAction { get; } = new();
        public Mock<IMemberTypeOrganiseAction> MemberAction { get; } = new();
        public Mock<IDataTypeOrganiseAction> DataAction { get; } = new();
        public BackofficeOrganiserNotificationHandler Handler { get; }
    }
}
