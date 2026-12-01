namespace Sofa.Flow.Projects;

public static class ProjectNumbers
{
    public static string TakeNext(Guid projectId) =>
        $"update flow.projects set last_work_item_number = last_work_item_number + 1 where id = '{projectId}'";
}
