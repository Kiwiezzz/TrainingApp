using System;
using System.Globalization;
using TrainingApp.Controllers;
using TrainingApp.Models;
using TrainingApp.Services;

namespace TrainingApp.Views.Setup;

public partial class BodyPage : ContentPage
{
    private readonly UserData userData = UserData.Instance;
    private bool _isKg = true;

    public BodyPage()
    {
        InitializeComponent();
        BtnContinue.IsEnabled = false;
        UpdateWeightUnitLabels();
    }

    private void UpdateWeightUnitLabels()
    {
        var loc = LocalizationService.Instance;
        lblPesoUnidad.Text = _isKg ? loc["Setup_WeightQuestionKg"] : loc["Setup_WeightQuestionLb"];
        btnKg.Text = _isKg ? loc["Setup_UnitButtonKg"] : loc["Setup_UnitButtonLb"];
    }

    private void kg_Clicked(object? sender, EventArgs e)
    {
        if (!string.IsNullOrWhiteSpace(entPeso.Text) &&
            float.TryParse(entPeso.Text.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out float currentVal) &&
            currentVal > 0f)
        {
            var currentWeight = new Weight(_isKg, currentVal);
            var converted = currentWeight.Convert();
            _isKg = converted.Kg;
            entPeso.Text = converted.Value.ToString("0.#", CultureInfo.InvariantCulture);
        }
        else
        {
            _isKg = !_isKg;
        }

        UpdateWeightUnitLabels();
    }

    private async void Button_Clicked(object? sender, EventArgs e)
    {
        var loc = LocalizationService.Instance;
        if (string.IsNullOrWhiteSpace(entEdad.Text) ||
            string.IsNullOrWhiteSpace(entAltura.Text) ||
            string.IsNullOrWhiteSpace(entPeso.Text))
        {
            await DisplayAlertAsync(loc["Common_Error"], loc["Setup_BodyMissingData"], loc["Common_Ok"]);
            return;
        }

        entEdad.TextColor = Colors.Black;
        entAltura.TextColor = Colors.Black;
        entPeso.TextColor = Colors.Black;

        string weightInKgText = entPeso.Text;
        if (!_isKg &&
            float.TryParse(entPeso.Text.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out float lbsVal))
        {
            var kgObj = new Weight(isKg: false, lbsVal).Convert();
            weightInKgText = kgObj.Value.ToString(CultureInfo.InvariantCulture);
        }

        if (UserData.TryParseBodyMetrics(entEdad.Text, entAltura.Text, weightInKgText, out int age, out int height, out int weightKg, out string errorMsg))
        {
            BtnContinue.IsEnabled = false;
            userData.SaveBodyData(age, height, weightKg);
            await Navigation.PushAsync(new GoalPage());
        }
        else
        {
            await DisplayAlertAsync(loc["Common_Validation"], errorMsg, loc["Common_Ok"]);
        }
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        BtnContinue.IsEnabled = true;
        UpdateWeightUnitLabels();
    }
}
