using System;
using TrainingApp.Controllers;
using TrainingApp.Enums;
using TrainingApp.Services;

namespace TrainingApp.Views.Setup;

public partial class GoalPage : ContentPage
{
    private readonly UserData userdata = UserData.Instance;
    private UserGoal userObjetive;
    private bool _updating;

    public GoalPage()
    {
        InitializeComponent();
    }

    private async void Button_Clicked(object? sender, EventArgs e)
    {
        bool hasSelection = chkDef.IsChecked || chkMus.IsChecked || chkFun.IsChecked;
        if (hasSelection)
        {
            BtnContinue.IsEnabled = false;
            userdata.SaveGoalData(userObjetive);
            await Navigation.PushAsync(new LevelPage());
        }
        else
        {
            var loc = LocalizationService.Instance;
            await DisplayAlertAsync(loc["Common_Validation"], loc["Setup_GoalValidation"], loc["Common_Ok"]);
        }
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        BtnContinue.IsEnabled = true;
    }

    private void chkDef_CheckedChanged(object? sender, CheckedChangedEventArgs e)
    {
        if (_updating || !e.Value) return;
        _updating = true;
        chkMus.IsChecked = false;
        chkFun.IsChecked = false;
        userObjetive = UserGoal.Definition;
        _updating = false;
    }

    private void chkMus_CheckedChanged(object? sender, CheckedChangedEventArgs e)
    {
        if (_updating || !e.Value) return;
        _updating = true;
        chkDef.IsChecked = false;
        chkFun.IsChecked = false;
        userObjetive = UserGoal.Muscle;
        _updating = false;
    }

    private void chkFun_CheckedChanged(object? sender, CheckedChangedEventArgs e)
    {
        if (_updating || !e.Value) return;
        _updating = true;
        chkDef.IsChecked = false;
        chkMus.IsChecked = false;
        userObjetive = UserGoal.Functional;
        _updating = false;
    }
}
