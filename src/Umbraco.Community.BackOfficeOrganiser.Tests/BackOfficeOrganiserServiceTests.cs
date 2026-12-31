using Microsoft.Extensions.Options;
using Moq;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;
using Umbraco.Community.BackOfficeOrganiser.Core.Composing;
using Umbraco.Community.BackOfficeOrganiser.Core.Models;
using Umbraco.Community.BackOfficeOrganiser.Core.OrganiseActions;
using Umbraco.Community.BackOfficeOrganiser.Core.Organisers;
using Umbraco.Community.BackOfficeOrganiser.Infrastructure;

namespace Umbraco.Community.BackOfficeOrganiser.Tests;

public class BackOfficeOrganiserServiceTests
{
    [Theory]
    [InlineData(OrganiseType.ContentTypes)]
    [InlineData(OrganiseType.MediaTypes)]
    [InlineData(OrganiseType.MemberTypes)]
    [InlineData(OrganiseType.DataTypes)]
    public async Task OrganiseAsync_DispatchesToMatchingOrganiser(OrganiseType organiseType)
    {
        var (service, mocks) = CreateService();

        var result = await service.OrganiseAsync(organiseType);

        Assert.True(result.Success);
        Assert.Equal(organiseType, result.Result);
        switch (organiseType)
        {
            case OrganiseType.ContentTypes:
                mocks.ContentTypes.Verify(x => x.GetAll(), Times.AtLeastOnce);
                break;
            case OrganiseType.MediaTypes:
                mocks.MediaTypes.Verify(x => x.GetAll(), Times.AtLeastOnce);
                break;
            case OrganiseType.MemberTypes:
                mocks.MemberTypes.Verify(x => x.GetAll(), Times.AtLeastOnce);
                break;
            case OrganiseType.DataTypes:
                mocks.DataTypes.Verify(x => x.GetAllAsync(It.IsAny<Guid[]>()), Times.AtLeastOnce);
                break;
        }
    }

    [Fact]
    public async Task OrganiseAsync_UnknownType_ReturnsFailedAttempt()
    {
        var (service, _) = CreateService();

        var result = await service.OrganiseAsync(OrganiseType.Unknown);

        Assert.False(result.Success);
        Assert.IsType<ArgumentOutOfRangeException>(result.Exception);
    }

    [Fact]
    public async Task SpecificOrganiseMethods_ReturnSucceededAttemptForTheirType()
    {
        var (service, _) = CreateService();

        Assert.Equal(OrganiseType.DataTypes, (await service.OrganiseDataTypesAsync()).Result);
        Assert.Equal(OrganiseType.MemberTypes, (await service.OrganiseMemberTypesAsync()).Result);
        Assert.Equal(OrganiseType.MediaTypes, (await service.OrganiseMediaTypesAsync()).Result);
        Assert.Equal(OrganiseType.ContentTypes, (await service.OrganiseContentTypesAsync()).Result);
    }

    [Fact]
    public void GetActions_ReturnsActionsFromMatchingOrganiser()
    {
        var dataAction = new FakeDataTypeAction();
        var contentAction = new FakeContentTypeAction();
        var mediaAction = new FakeMediaTypeAction();
        var memberAction = new FakeMemberTypeAction();
        var (service, _) = CreateService(dataAction, contentAction, mediaAction, memberAction);

        Assert.Same(dataAction, Assert.Single(service.GetActions(OrganiseType.DataTypes)));
        Assert.Same(contentAction, Assert.Single(service.GetActions(OrganiseType.ContentTypes)));
        Assert.Same(mediaAction, Assert.Single(service.GetActions(OrganiseType.MediaTypes)));
        Assert.Same(memberAction, Assert.Single(service.GetActions(OrganiseType.MemberTypes)));
        Assert.Empty(service.GetActions(OrganiseType.Unknown));
    }

    private static (BackOfficeOrganiserService Service, ServiceMocks Mocks) CreateService(
        IDataTypeOrganiseAction? dataAction = null,
        IContentTypeOrganiseAction? contentAction = null,
        IMediaTypeOrganiseAction? mediaAction = null,
        IMemberTypeOrganiseAction? memberAction = null)
    {
        var mocks = new ServiceMocks();
        var dataTypeOrganiser = new DataTypeOrganiser(
            new RecordingLogger<DataTypeOrganiser>(),
            mocks.DataTypes.Object,
            mocks.DataTypeContainers.Object,
            new DataTypeOrganiseActionCollection(() => dataAction is null ? [] : [dataAction]));
        var contentTypeOrganiser = new ContentTypeOrganiser(
            new RecordingLogger<ContentTypeOrganiser>(),
            mocks.ContentTypes.Object,
            new ContentTypeOrganiseActionCollection(() => contentAction is null ? [] : [contentAction]));
        var mediaTypeOrganiser = new MediaTypeOrganiser(
            new RecordingLogger<MediaTypeOrganiser>(),
            mocks.MediaTypes.Object,
            new MediaTypeOrganiseActionCollection(() => mediaAction is null ? [] : [mediaAction]));
        var memberTypeOrganiser = new MemberTypeOrganiser(
            new RecordingLogger<MemberTypeOrganiser>(),
            mocks.MemberTypes.Object,
            new MemberTypeOrganiseActionCollection(() => memberAction is null ? [] : [memberAction]));

        var service = new BackOfficeOrganiserService(
            new RecordingLogger<BackOfficeOrganiserService>(),
            contentTypeOrganiser,
            mediaTypeOrganiser,
            memberTypeOrganiser,
            dataTypeOrganiser);
        return (service, mocks);
    }

    private sealed class ServiceMocks
    {
        public Mock<IContentTypeService> ContentTypes { get; } = new();
        public Mock<IMediaTypeService> MediaTypes { get; } = new();
        public Mock<IMemberTypeService> MemberTypes { get; } = new();
        public Mock<IDataTypeService> DataTypes { get; } = new();
        public Mock<IDataTypeContainerService> DataTypeContainers { get; } = new();

        public ServiceMocks()
        {
            ContentTypes.Setup(x => x.GetAll()).Returns([]);
            ContentTypes.Setup(x => x.GetContainers(It.IsAny<int[]>())).Returns([]);
            MediaTypes.Setup(x => x.GetAll()).Returns([]);
            MediaTypes.Setup(x => x.GetContainers(It.IsAny<int[]>())).Returns([]);
            MemberTypes.Setup(x => x.GetAll()).Returns([]);
            MemberTypes.Setup(x => x.GetContainers(It.IsAny<int[]>())).Returns([]);
            DataTypes.Setup(x => x.GetAllAsync(It.IsAny<Guid[]>())).ReturnsAsync([]);
            DataTypeContainers.Setup(x => x.GetAllAsync()).ReturnsAsync([]);
        }
    }

    private sealed class FakeDataTypeAction : IDataTypeOrganiseAction
    {
        public string Name => "Data";
        public string Description => "Data description";
        public bool CanMove(IDataType dataType, IDataTypeService dataTypeService, IDataTypeContainerService dataTypeContainerService) => false;
        public Task MoveAsync(IDataType dataType, IDataTypeService dataTypeService, IDataTypeContainerService dataTypeContainerService) => Task.CompletedTask;
    }

    private sealed class FakeContentTypeAction : IContentTypeOrganiseAction
    {
        public string Name => "Content";
        public string Description => "Content description";
        public bool CanMove(IContentType contentType, IContentTypeService contentTypeService) => false;
        public Task MoveAsync(IContentType contentType, IContentTypeService contentTypeService) => Task.CompletedTask;
    }

    private sealed class FakeMediaTypeAction : IMediaTypeOrganiseAction
    {
        public string Name => "Media";
        public string Description => "Media description";
        public bool CanMove(IMediaType mediaType, IMediaTypeService mediaTypeService) => false;
        public Task MoveAsync(IMediaType mediaType, IMediaTypeService mediaTypeService) => Task.CompletedTask;
    }

    private sealed class FakeMemberTypeAction : IMemberTypeOrganiseAction
    {
        public string Name => "Member";
        public string Description => "Member description";
        public bool CanMove(IMemberType memberType, IMemberTypeService memberTypeService) => false;
        public Task MoveAsync(IMemberType memberType, IMemberTypeService memberTypeService) => Task.CompletedTask;
    }
}
