using System.Security.Cryptography;

namespace Contabilidad.Api.Seguridad;

/// <summary>
/// Hash de contraseñas con PBKDF2 (SHA-256) y una sal aleatoria por usuario.
/// Formato guardado: "PBKDF2$iteraciones$sal$hash" (sal y hash en Base64).
/// </summary>
public static class Contrasenas
{
    private const int Iteraciones = 100_000;
    private const int TamanoSal = 16;
    private const int TamanoHash = 32;

    public static string Hashear(string clave)
    {
        byte[] sal = RandomNumberGenerator.GetBytes(TamanoSal);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(clave, sal, Iteraciones, HashAlgorithmName.SHA256, TamanoHash);
        return $"PBKDF2${Iteraciones}${Convert.ToBase64String(sal)}${Convert.ToBase64String(hash)}";
    }

    public static bool Verificar(string clave, string claveHash)
    {
        string[] partes = claveHash.Split('$');
        if (partes.Length != 4 || partes[0] != "PBKDF2" || !int.TryParse(partes[1], out int iteraciones))
            return false;

        byte[] sal = Convert.FromBase64String(partes[2]);
        byte[] hashGuardado = Convert.FromBase64String(partes[3]);
        byte[] hashCalculado = Rfc2898DeriveBytes.Pbkdf2(clave, sal, iteraciones, HashAlgorithmName.SHA256, hashGuardado.Length);

        // Comparación de tiempo constante.
        return CryptographicOperations.FixedTimeEquals(hashCalculado, hashGuardado);
    }
}
