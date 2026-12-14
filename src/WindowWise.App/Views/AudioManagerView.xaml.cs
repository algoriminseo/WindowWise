using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using WindowWise.Localization;
using WindowWise.Models;
using WindowWise.Services;
using WindowWise.ViewModels;

namespace WindowWise.Views
{
    /// <summary>
    /// AudioManagerView.xaml에 대한 상호 작용 논리
    /// </summary>
    public partial class AudioManagerView : UserControl
    {
        public AudioManagerView(AudioManagerViewModel audioManagerViewModel)
        {
            InitializeComponent();
            DataContext = audioManagerViewModel;
        }

        private void Device_SetDefault(object sender, RoutedEventArgs e)
        {
            if (((Button)sender).DataContext is AudioDeviceWrapper device && DataContext is AudioManagerViewModel vm)
            {
                vm.AudioInfo.TrySetDefaultOutputDevice(device.Id);
            }
        }

        private void Preset_Save_New(object sender, RoutedEventArgs e)
        {
            if (DataContext is not AudioManagerViewModel vm) return;

            string name = PresetNameInput.Text.Trim();
            if (name.Length == 0) return;

            vm.AudioPreset.SaveNewPreset(name);
            PresetNameInput.Clear();
        }

        private void Preset_Save(object sender, RoutedEventArgs e)
        {
            if (((Button)sender).DataContext is PresetInfo presetInfo && DataContext is AudioManagerViewModel vm)
            {
                vm.AudioPreset.SavePreset(presetInfo.Id);
            }
        }

        private void Preset_Apply(object sender, RoutedEventArgs e)
        {
            if (((Button)sender).DataContext is PresetInfo presetInfo && DataContext is AudioManagerViewModel vm)
            {
                vm.AudioPreset.LoadPreset(presetInfo.Id);
            }
        }

        private void Preset_Delete(object sender, RoutedEventArgs e)
        {
            if (((Button)sender).DataContext is not PresetInfo presetInfo || DataContext is not AudioManagerViewModel vm)
                return;

            string presetName = string.IsNullOrWhiteSpace(presetInfo.Name) ? UiText.Text("Preset") : presetInfo.Name;
            string message = UiText.Text("Are you sure you want to delete the preset \"{0}\"?", presetName);
            string title = UiText.Text("Delete preset");

            Window? owner = Window.GetWindow(this);
            MessageBoxResult result = owner is null
                ? MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No)
                : MessageBox.Show(owner, message, title, MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No);

            if (result == MessageBoxResult.Yes)
            {
                vm.AudioPreset.DeletePreset(presetInfo.Id);
            }
        }
        private void Preset_Edit(object sender, RoutedEventArgs e)
        {
            if (((Button)sender).DataContext is PresetInfo presetInfo && DataContext is AudioManagerViewModel vm)
            {
                vm.BeginEditPreset(presetInfo.Id);
            }
        }

        private void PresetEdit_SetDefault(object sender, RoutedEventArgs e)
        {
            if (((Button)sender).DataContext is EditablePresetDevice device && DataContext is AudioManagerViewModel vm)
            {
                vm.EditingPreset?.SetAsDefault(device);
            }
        }

        private void PresetEdit_RemoveDevice(object sender, RoutedEventArgs e)
        {
            if (((Button)sender).DataContext is EditablePresetDevice device && DataContext is AudioManagerViewModel vm)
            {
                vm.EditingPreset?.RemoveDeviceFromPreset(device);
            }
        }

        private void PresetEdit_AddDevice(object sender, RoutedEventArgs e)
        {
            if (((Button)sender).DataContext is EditablePresetDevice device && DataContext is AudioManagerViewModel vm)
            {
                vm.EditingPreset?.AddDeviceToPreset(device);
            }
        }

        private void PresetEdit_Save(object sender, RoutedEventArgs e)
        {
            if (DataContext is AudioManagerViewModel vm)
            {
                vm.SaveEditingPreset();
            }
        }

        private void PresetEdit_Cancel(object sender, RoutedEventArgs e)
        {
            if (DataContext is AudioManagerViewModel vm)
            {
                vm.CancelEditingPreset();
            }
        }
    }
}
