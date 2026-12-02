using Plugin.Maui.Audio;
using System;
using System.Timers;
using TrainingApp.Models;

namespace TrainingApp.Views.AppShell;

public partial class Timer : ContentPage
{
    private TimeSpan initialTime;
    private int initialDseconds => (int)initialTime.TotalMilliseconds / 100;
    private int tiempoTranscurrido;
    private int _remainingDSeconds => Math.Max(0, initialDseconds - tiempoTranscurrido);
    static string StringDSeconds(int dSeconds) => TimeSpan.FromMilliseconds(Math.Max(0, dSeconds) * 100).ToString(@"mm\:ss\.f");

    private string timeString => countDown ? StringDSeconds(_remainingDSeconds) : StringDSeconds(tiempoTranscurrido);

    private bool executing;
    private bool countDown;

    private readonly System.Timers.Timer mainTimer = new System.Timers.Timer(100);
    private IAudioPlayer? _audioPlayer;

    public Timer()
    {
        InitializeComponent();
        mainTimer.Elapsed += TimerAlTranscurrir;
        _ = IniciarReproductorAsync();
        lblTiempo.Text = timeString;
    }

    public Timer(Exercise ex, int numberExercice)
    {
        InitializeComponent();

        lblTitulo.Text = "Ejercicio " + numberExercice;
        lblNombre.Text = ex.Name;

        if (ex.IsReps)
        {
            countDown = false;
            lblExtra.Text = "Repeticiones: " + ex.Reps;
        }
        else
        {
            countDown = true;
            initialTime = TimeSpan.FromSeconds(ex.CountDown);
            lblExtra.Text = "Debes durar hasta que termine el tiempo";
        }

        lblTiempo.Text = timeString;
        mainTimer.Elapsed += TimerAlTranscurrir;
        _ = IniciarReproductorAsync();
    }

    public Timer(int recoveryTimeSeconds)
    {
        InitializeComponent();
        countDown = true;
        initialTime = TimeSpan.FromSeconds(recoveryTimeSeconds);

        lblTitulo.Text = "Descanso";
        lblNombre.Text = "Tómate un respiro...";
        lblTiempo.Text = timeString;

        mainTimer.Elapsed += TimerAlTranscurrir;
        _ = IniciarReproductorAsync();
    }

    protected override void OnDisappearing()
    {
        mainTimer.Stop();
        executing = false;
        _audioPlayer?.Stop();
        base.OnDisappearing();
    }

    private void TimerAlTranscurrir(object? sender, ElapsedEventArgs e)
    {
        tiempoTranscurrido++;

        MainThread.BeginInvokeOnMainThread(() =>
        {
            lblTiempo.Text = timeString;
            if (countDown && _remainingDSeconds <= 0)
            {
                mainTimer.Stop();
                executing = false;
                btnInicioPausa.Source = "play";
                ActivateAlarm();
            }
        });
    }

    private void BtnInicioPausa_Clicked(object? sender, EventArgs e)
    {
        if (executing)
        {
            mainTimer.Stop();
            executing = false;
            btnInicioPausa.Source = "play";
        }
        else
        {
            mainTimer.Start();
            executing = true;
            btnInicioPausa.Source = "pause";
        }
    }

    private void BtnReiniciar_Clicked(object? sender, EventArgs e)
    {
        Reiniciar();
    }

    private void Reiniciar()
    {
        executing = false;
        mainTimer.Stop();
        tiempoTranscurrido = 0;

        lblTiempo.Text = countDown ? StringDSeconds(initialDseconds) : StringDSeconds(0);
        btnInicioPausa.Source = "play";
    }

    private async Task IniciarReproductorAsync()
    {
        try
        {
            var stream = await FileSystem.OpenAppPackageFileAsync("alarm.mp3");
            _audioPlayer = AudioManager.Current.CreatePlayer(stream);
        }
        catch
        {
            _audioPlayer = null;
        }
    }

    private void ActivateAlarm()
    {
        btnParar.IsVisible = true;
        _audioPlayer?.Play();
    }

    private void OnStopAlarmClicked(object? sender, EventArgs e)
    {
        btnParar.IsVisible = false;
        _audioPlayer?.Stop();
    }
}
