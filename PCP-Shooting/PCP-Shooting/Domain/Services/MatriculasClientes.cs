using System.Globalization;
using System.Security.Cryptography;
using PCP_Shooting.Domain.Interfaces;
namespace PCP_Shooting.Domain.Services;

public sealed class MatriculasClientes : IMatriculasClientes
{
    public string Generar()=>RandomNumberGenerator.GetInt32(100000000,1000000000).ToString(CultureInfo.InvariantCulture);
}
