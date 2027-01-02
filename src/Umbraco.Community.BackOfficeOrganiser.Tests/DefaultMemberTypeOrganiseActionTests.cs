using Moq;
using Umbraco.Cms.Core;
using CmsConstants = Umbraco.Cms.Core.Constants;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;
using Umbraco.Community.BackOfficeOrganiser.Infrastructure.OrganiseActions;

namespace Umbraco.Community.BackOfficeOrganiser.Tests;

public class DefaultMemberTypeOrganiseActionTests
{
    private readonly DefaultMemberTypeOrganiseAction _action = new();

    [Fact]
    public void CanMove_ReturnsTrueForAnyMemberType()
    {
        var memberType = TestHelpers.CreateMemberType();

        Assert.True(_action.CanMove(memberType.Object, Mock.Of<IMemberTypeService>()));
    }

    [Fact]
    public async Task MoveAsync_Composition_MovesToCompositionsFolder()
    {
        var memberType = TestHelpers.CreateMemberType(compositionIds: [1]);
        var folder = TestHelpers.CreateContainer(10, "Compositions");
        var service = CreateMemberTypeService([folder]);

        await _action.MoveAsync(memberType.Object, service.Object);

        service.Verify(x => x.MoveAsync(memberType.Object.Key, folder.Key), Times.Once);
    }

    [Fact]
    public async Task MoveAsync_ElementType_MovesToElementTypesFolder()
    {
        var memberType = TestHelpers.CreateMemberType(isElement: true);
        var folder = TestHelpers.CreateContainer(10, "Element Types");
        var service = CreateMemberTypeService([folder]);

        await _action.MoveAsync(memberType.Object, service.Object);

        service.Verify(x => x.MoveAsync(memberType.Object.Key, folder.Key), Times.Once);
    }

    [Fact]
    public async Task MoveAsync_PlainMemberType_MovesToRoot()
    {
        var memberType = TestHelpers.CreateMemberType();
        var service = CreateMemberTypeService([]);

        await _action.MoveAsync(memberType.Object, service.Object);

        service.Verify(x => x.MoveAsync(memberType.Object.Key, CmsConstants.System.RootKey), Times.Once);
    }

    [Fact]
    public async Task MoveAsync_CompositionThatIsAlsoElement_PrioritisesCompositionsFolder()
    {
        var memberType = TestHelpers.CreateMemberType(isElement: true, compositionIds: [1]);
        var compositionsFolder = TestHelpers.CreateContainer(10, "Compositions");
        var service = CreateMemberTypeService([compositionsFolder]);

        await _action.MoveAsync(memberType.Object, service.Object);

        service.Verify(x => x.MoveAsync(memberType.Object.Key, compositionsFolder.Key), Times.Once);
    }

    private static Mock<IMemberTypeService> CreateMemberTypeService(IEnumerable<EntityContainer> containers)
    {
        var service = new Mock<IMemberTypeService>();
        service.Setup(x => x.GetContainers(It.IsAny<int[]>())).Returns(containers);
        return service;
    }
}
