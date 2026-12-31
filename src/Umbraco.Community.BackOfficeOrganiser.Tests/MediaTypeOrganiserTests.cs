using Moq;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;
using Umbraco.Community.BackOfficeOrganiser.Core.Composing;
using Umbraco.Community.BackOfficeOrganiser.Core.OrganiseActions;
using Umbraco.Community.BackOfficeOrganiser.Core.Organisers;

namespace Umbraco.Community.BackOfficeOrganiser.Tests;

public class MediaTypeOrganiserTests
{
    [Fact]
    public async Task OrganiseAsync_WhenActionCanMove_CallsMoveAsync()
    {
        var mediaType = TestHelpers.CreateMediaType();
        var service = new Mock<IMediaTypeService>();
        var action = new Mock<IMediaTypeOrganiseAction>();
        action.Setup(x => x.CanMove(mediaType.Object, service.Object)).Returns(true);
        action.Setup(x => x.MoveAsync(mediaType.Object, service.Object)).Returns(Task.CompletedTask);
        var organiser = CreateOrganiser(service.Object, action.Object);

        await organiser.OrganiseAsync(mediaType.Object);

        action.Verify(x => x.MoveAsync(mediaType.Object, service.Object), Times.Once);
    }

    [Fact]
    public async Task OrganiseAsync_WhenNoActionCanMove_DoesNotMove()
    {
        var mediaType = TestHelpers.CreateMediaType();
        var service = new Mock<IMediaTypeService>();
        var action = new Mock<IMediaTypeOrganiseAction>();
        action.Setup(x => x.CanMove(mediaType.Object, service.Object)).Returns(false);
        var organiser = CreateOrganiser(service.Object, action.Object);

        await organiser.OrganiseAsync(mediaType.Object);

        action.Verify(x => x.MoveAsync(It.IsAny<IMediaType>(), It.IsAny<IMediaTypeService>()), Times.Never);
    }

    [Fact]
    public async Task OrganiseAllAsync_OrganisesEveryMediaTypeAndDeletesOnlyEmptyContainers()
    {
        var contained = TestHelpers.CreateMediaType(1);
        contained.SetupGet(x => x.ParentId).Returns(10);
        var other = TestHelpers.CreateMediaType(2);
        var nonEmptyContainer = TestHelpers.CreateContainer(10, "Image");
        var emptyContainer = TestHelpers.CreateContainer(11, "Empty");
        var service = new Mock<IMediaTypeService>();
        service.Setup(x => x.GetAll()).Returns([contained.Object, other.Object]);
        service.Setup(x => x.GetContainers(It.IsAny<int[]>())).Returns([nonEmptyContainer, emptyContainer]);
        var action = new Mock<IMediaTypeOrganiseAction>();
        action.Setup(x => x.CanMove(It.IsAny<IMediaType>(), service.Object)).Returns(true);
        action.Setup(x => x.MoveAsync(It.IsAny<IMediaType>(), service.Object)).Returns(Task.CompletedTask);
        var organiser = CreateOrganiser(service.Object, action.Object);

        await organiser.OrganiseAllAsync();

        action.Verify(x => x.MoveAsync(contained.Object, service.Object), Times.Once);
        action.Verify(x => x.MoveAsync(other.Object, service.Object), Times.Once);
        service.Verify(x => x.DeleteContainer(emptyContainer.Id, It.IsAny<int>()), Times.Once);
        service.Verify(x => x.DeleteContainer(nonEmptyContainer.Id, It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public void GetOrganiseActions_ReturnsConfiguredActions()
    {
        var action = Mock.Of<IMediaTypeOrganiseAction>();
        var organiser = CreateOrganiser(Mock.Of<IMediaTypeService>(), action);

        Assert.Same(action, Assert.Single(organiser.GetOrganiseActions()));
    }

    private static MediaTypeOrganiser CreateOrganiser(IMediaTypeService service, params IMediaTypeOrganiseAction[] actions) =>
        new(
            new RecordingLogger<MediaTypeOrganiser>(),
            service,
            new MediaTypeOrganiseActionCollection(() => actions));
}
