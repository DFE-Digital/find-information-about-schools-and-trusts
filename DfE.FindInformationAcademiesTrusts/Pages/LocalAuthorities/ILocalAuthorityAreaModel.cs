namespace DfE.FindInformationAcademiesTrusts.Pages.LocalAuthorities;

public interface ILocalAuthorityAreaModel
{
    string LaName { get; }
    string LaCode { get; }
    string ActiveTab { get; }
    int SchoolCount { get; }
}
