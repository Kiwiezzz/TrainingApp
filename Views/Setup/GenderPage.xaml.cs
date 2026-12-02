using TrainingApp.Controllers;
using TrainingApp.Enums;

namespace TrainingApp.Views.Setup;

public partial class GenderPage : ContentPage
{
    UserData userdata = UserData.Instance;
    bool isMale;
    public GenderPage()
    {
        InitializeComponent();
        isMale = true;

        BtnMale.Source = "male_on.svg";
        BtnFemale.Source = "female_off.svg";

    }

    private void Male_Clicked(object sender, EventArgs e)
    {
        BtnFemale.Source = "female_off.svg";
        BtnMale.Source = "male_on.svg";
        isMale = true;

    }

    private void Female_Clicked(object sender, EventArgs e)
    {
        BtnFemale.Source = "female_on.svg";
        BtnMale.Source = "male_off.svg";
        isMale = false;
    }

    private async void Button_Clicked(object sender, EventArgs e)
    {
        BtnContinue.IsEnabled = false;
        UserGender _gender = isMale ? UserGender.Male : UserGender.Female;
        userdata.SaveGenderData(_gender);
        await Navigation.PushAsync(new BodyPage());

    }
    protected override void OnAppearing()
    {
        base.OnAppearing();
        BtnContinue.IsEnabled = true;
    }
}