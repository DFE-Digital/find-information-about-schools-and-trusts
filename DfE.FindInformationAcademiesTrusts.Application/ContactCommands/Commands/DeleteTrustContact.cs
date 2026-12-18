using DfE.FindInformationAcademiesTrusts.Application.ContactCommands.Models;
using DfE.FindInformationAcademiesTrusts.Domain.Entities;
using DfE.FindInformationAcademiesTrusts.Domain.Enums;
using DfE.FindInformationAcademiesTrusts.Domain.Interfaces.Repositories;
using MediatR;

namespace DfE.FindInformationAcademiesTrusts.Application.ContactCommands.Commands;

public record DeleteTrustContactCommand(
    int Uid
) : IRequest<ContactUpdated>;

public class DeleteTrustContact
{
    public class DeleteTrustContactCommandHandler(ITrustContactRepository contactRepository)
        : IRequestHandler<DeleteTrustContactCommand, ContactUpdated>
    {
        public async Task<ContactUpdated> Handle(DeleteTrustContactCommand request,
            CancellationToken cancellationToken)
        {
            var contact = await contactRepository.GetTrustContactAsync(request.Uid, TrustContactRole.TrustRegulationLead, cancellationToken);

            if (contact is null)
            {
                return new ContactUpdated(false, false);
            }

            await contactRepository.RemoveAsync(contact, cancellationToken);

            return new ContactUpdated(true, true);
        }
    }
}
