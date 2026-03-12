using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System;

namespace RevitApiOnline.MEP_Clash_Quick_Checker
{
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    public class RunClashCheckCommand : IExternalCommand
    {
        private static ClashResultWindow _window;

        public Result Execute(
            ExternalCommandData data,
            ref string msg,
            ElementSet els)
        {
            UIDocument uidoc = data.Application.ActiveUIDocument;
            Document doc = uidoc.Document;

            try
            {
                // Nếu window đã mở → focus lại
                if (_window != null && _window.IsLoaded)
                {
                    _window.Show();
                    _window.Activate();
                    return Result.Succeeded;
                }
                // Tạo window mới — ViewModel tự chạy RunCheck
                _window = new ClashResultWindow(uidoc);
                _window.Closed += (s, e) => _window = null;
                _window.Show();
                return Result.Succeeded;

            }
            catch (Exception ex)
            {
                msg = ex.Message;
                return Result.Failed;
            }
        }
    }
}