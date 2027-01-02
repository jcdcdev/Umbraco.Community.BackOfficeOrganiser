using Moq;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;
using Umbraco.Community.BackOfficeOrganiser.Core.Composing;
using Umbraco.Community.BackOfficeOrganiser.Core.OrganiseActions;
using Umbraco.Community.BackOfficeOrganiser.Core.Organisers;

namespace Umbraco.Community.BackOfficeOrganiser.Tests;

public class MemberTypeOrganiserTests
{
    [Fact]
    public async Task OrganiseAsync_WhenActionCanMove_CallsMoveAsync()
    {
        var memberType = TestHelpers.CreateMemberType();
        var service = new Mock<IMemberTypeService>();
        var action = new Mock<IMemberTypeOrganiseAction>();
        action.Setup(x => x.CanMove(memberType.Object, service.Object)).Returns(true);
        action.Setup(x => x.MoveAsync(memberType.Object, service.Object)).Returns(Task.CompletedTask);
        var organiser = CreateOrganiser(service.Object, action.Object);

        await organiser.OrganiseAsync(memberType.Object);

        action.Verify(x => x.MoveAsync(memberType.Object, service.Object), Times.Once);
    }

    [Fact]
    public async Task OrganiseAsync_WhenNoActionCanMove_DoesNotMove()
    {
        var memberType = TestHelpers.CreateMemberType();
        var service = new Mock<IMemberTypeService>();
        var action = new Mock<IMemberTypeOrganiseAction>();
        action.Setup(x => x.CanMove(memberType.Object, service.Object)).Returns(false);
        var organiser = CreateOrganiser(service.Object, action.Object);

        await organiser.OrganiseAsync(memberType.Object);

        action.Verify(x => x.MoveAsync(It.IsAny<IMemberType>(), It.IsAny<IMemberTypeService>()), Times.Never);
    }

    [Fact]
    public async Task OrganiseAllAsync_OrganisesEveryMemberTypeAndDeletesOnlyEmptyContainers()
    {
        var contained = TestHelpers.CreateMemberType(1);
        contained.SetupGet(x => x.ParentId).Returns(10);
        var other = TestHelpers.CreateMemberType(2);
        var nonEmptyContainer = TestHelpers.CreateContainer(10, "Compositions");
        var emptyContainer = TestHelpers.CreateContainer(11, "Empty");
        var service = new Mock<IMemberTypeService>();
        service.Setup(x => x.GetAll()).Returns([contained.Object, other.Object]);
        service.Setup(x => x.GetContainers(It.IsAny<int[]>())).Returns([nonEmptyContainer, emptyContainer]);
        var action = new Mock<IMemberTypeOrganiseAction>();
        action.Setup(x => x.CanMove(It.IsAny<IMemberType>(), service.Object)).Returns(true);
        action.Setup(x => x.MoveAsync(It.IsAny<IMemberType>(), service.Object)).Returns(Task.CompletedTask);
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
        var action = Mock.Of<IMemberTypeOrganiseAction>();
        var organiser = CreateOrganiser(Mock.Of<IMemberTypeService>(), action);

        Assert.Same(action, Assert.Single(organiser.GetOrganiseActions()));
    }

    private static MemberTypeOrganiser CreateOrganiser(IMemberTypeService service, params IMemberTypeOrganiseAction[] actions) =>
        new(
            new RecordingLogger<MemberTypeOrganiser>(),
            service,
            new MemberTypeOrganiseActionCollection(() => actions));
}
