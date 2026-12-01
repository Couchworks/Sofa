namespace Sofa.Flow.Projects;

public static class ProjectNames
{
    public static string Select(string schema) => $"select name from {schema}.projects";
}
