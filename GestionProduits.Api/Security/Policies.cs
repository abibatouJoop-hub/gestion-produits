namespace GestionProduits.Api.Security;

public static class Policies
{
    public const string AdminOnly = "AdminOnly";
    public const string UserOrAdmin = "UserOrAdmin";
}