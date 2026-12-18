using DfE.FindInformationAcademiesTrusts.Application.ContactCommands.Commands;
using DfE.FindInformationAcademiesTrusts.Domain.Entities;
using DfE.FindInformationAcademiesTrusts.Domain.Enums;
using DfE.FindInformationAcademiesTrusts.Domain.Interfaces.Repositories;
using Moq;

namespace DfE.FindInformationAcademiesTrusts.Application.UnitTests.ContactCommands.Commands;

public class DeleteTrustContactTests
{
    private readonly Mock<ITrustContactRepository> _mockContactRepository = new();
    private readonly DeleteTrustContact.DeleteTrustContactCommandHandler _handler;

    public DeleteTrustContactTests()
    {
        _handler = new DeleteTrustContact.DeleteTrustContactCommandHandler(_mockContactRepository.Object);
    }

    [Fact]
    public async Task Handle_NoExistingContact_ReturnsNotUpdatedAndDoesNotDelete()
    {
        var result = await _handler.Handle(new DeleteTrustContactCommand(1234), CancellationToken.None);

        Assert.False(result.NameUpdated);
        Assert.False(result.EmailUpdated);
        _mockContactRepository.Verify(
            repo => repo.RemoveAsync(It.IsAny<TrustContact>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_ExistingContact_DeletesAndReturnsUpdated()
    {
        var existing = new TrustContact
            { Uid = 1234, Role = TrustContactRole.TrustRegulationLead, Name = "Name", Email = "name@education.gov.uk" };
        _mockContactRepository
            .Setup(repo => repo.GetTrustContactAsync(1234, TrustContactRole.TrustRegulationLead, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);

        var result = await _handler.Handle(new DeleteTrustContactCommand(1234), CancellationToken.None);

        Assert.True(result.NameUpdated);
        Assert.True(result.EmailUpdated);
        _mockContactRepository.Verify(
            repo => repo.RemoveAsync(existing, It.IsAny<CancellationToken>()), Times.Once);
    }
}
