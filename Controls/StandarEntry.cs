namespace TrainingApp.Controls;

public class StandarEntry : Entry
{
    public static readonly BindableProperty CornerRadiusProperty =
        BindableProperty.Create(nameof(CornerRadius), returnType: typeof(int), declaringType: typeof(StandarEntry), defaultValue: 0);

    public int CornerRadius
    {
        get => (int)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }
}
