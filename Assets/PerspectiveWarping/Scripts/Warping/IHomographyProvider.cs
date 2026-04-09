namespace PerspectiveWarping.Warping
{
    /// <summary>
    /// Homografi matrisini saglayan herhangi bir sistemin uymasi gereken arayuz.
    /// </summary>
    public interface IHomographyProvider
    {
        float[,] GetHomographyMatrix(int width, int height);
    }
}