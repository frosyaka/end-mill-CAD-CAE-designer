using System;
using System.Collections.Generic;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swconst;
using WindowsFormsApp1.Domain;

namespace WindowsFormsApp1.SolidWorks
{
    public class ModelBuilder
    {
        private const double MillimetersPerMeter = 1000d;
        private const int OriginalCircularPatternInstanceCount = 4;

        private readonly ISolidWorksDocumentProvider documentProvider;
        private string lastError;

        private bool selectionStatus;
        private ModelDoc2 part;
        private SketchSegment sketchSegment;
        private FeatureManager featureManager;
        private string cutSketchName1, cutSketchName2, cutSketchName3, cutName1, cutName2, cutName3, helixName1, helixName2, helixName3, planeName, bodyName1, bodyName2, bodyName3, bodyName4;

        public ModelBuilder(ISolidWorksDocumentProvider documentProvider = null)
        {
            this.documentProvider = documentProvider ?? new SolidWorksDocumentProvider();
        }

        public OperationResult<CutterBuildResult> Build(CutterParameters parameters)
        {
            if (parameters == null)
            {
                return OperationResult<CutterBuildResult>.Fail("Параметры фрезы не заданы.");
            }

            try
            {
                lastError = null;
                string[] bodyNames = BuildInternal(
                    parameters.Diameter,
                    parameters.ShankDiameter,
                    parameters.WorkingLength,
                    parameters.TotalLength - parameters.WorkingLength,
                    parameters.FirstAngle,
                    parameters.SecondAngle,
                    parameters.F1,
                    parameters.H,
                    parameters.R,
                    parameters.F2,
                    parameters.ThirdAngle,
                    parameters.FourthAngle,
                    parameters.AdditionalLength);

                if (bodyNames == null)
                {
                    return OperationResult<CutterBuildResult>.Fail(lastError ?? "Не удалось построить модель фрезы.");
                }

                return OperationResult<CutterBuildResult>.Success(new CutterBuildResult(bodyNames));
            }
            catch (Exception ex)
            {
                return OperationResult<CutterBuildResult>.Fail($"Ошибка построения модели: {ex.Message}");
            }
        }

        private string[] BuildInternal(float d, float d1, int l, int L, int angle1, int angle2, float f1, float h, float r, float f2, int angle3, int angle4, int l2)
        {
            OperationResult<ModelDoc2> modelResult = documentProvider.GetActiveModelDocument();
            if (!modelResult.IsSuccess)
            {
                SetLastError(modelResult.ErrorMessage);
                return null;
            }

            part = modelResult.Value;

            Clear();

            featureManager = part.FeatureManager;

            if (!TryBuildCylinders(d, d1, l, L, l2))
            {
                return null;
            }
            if (!TryCreatingCircuit(d, l, angle1, angle2, f1, h, r))
            {
                return null;
            }
            if (!TryCut())
            {
                return null;
            }
            if (!TryCreatingCircuit2(d, d1, l))
            {
                return null;
            }

            featureManager = part.FeatureManager;

            // Выбор эскиза и спирали для создания выреза  
            bool sketchSelected = part.Extension.SelectByID2(cutSketchName2, "SKETCH", 0, 0, 0, true, 0, null, 0);
            bool spiralSelected = part.Extension.SelectByID2(helixName2, "REFERENCECURVES", 0, 0, 0, true, 0, null, 0);

            if (sketchSelected && spiralSelected)
            {
                // Создаем определение для выреза по траектории
                var swFeatData = featureManager.CreateDefinition((int)swFeatureNameID_e.swFmSweepCut);

                // Настройка параметров выреза
                swFeatData.AdvancedSmoothing = false;
                swFeatData.AlignWithEndFaces = 1;
                swFeatData.AssemblyFeatureScope = true;
                swFeatData.AutoSelect = true;
                swFeatData.AutoSelectComponents = true;
                swFeatData.D1ReverseTwistDir = false;
                swFeatData.Direction = -1; // Направление выреза
                swFeatData.EndTangencyType = 0;
                swFeatData.FeatureScope = true;
                swFeatData.MaintainTangency = false;
                swFeatData.MergeSmoothFaces = true;
                swFeatData.PathAlignmentType = 10; // Тип выравнивания пути
                swFeatData.PropagateFeatureToParts = false;
                swFeatData.StartTangencyType = 0;
                swFeatData.ThinFeature = false; // Не использовать тонкий вырез
                swFeatData.ThinWallType = 0;
                swFeatData.TwistControlType = 0; // Тип управления скручиванием
                swFeatData.SetTwistAngle(0); // Угол скручивания
                swFeatData.SetWallThickness(true, 0); // Толщина стенки (если ThinFeature = true)

                // Создание выреза
                Feature myFeature22 = featureManager.CreateFeature(swFeatData);

                if (myFeature22 == null)
                {
                    SetLastError("Ошибка при выполнении выреза. Проверьте параметры и геометрию.");
                    return null;
                }
                else
                {
                    cutName2 = myFeature22.Name;
                }
            }
            else
            {
                SetLastError("Ошибка при выполнении выреза 2.");
                return null;
            }
            part.ClearSelection2(true);

            part.ActivateSelectedFeature();

            // Снова выбираем первое тело  
            part.Extension.SelectByID2(cutName1, "BODYFEATURE", 0, 0, 0, true, 4, null, 0);
            part.Extension.SelectByRay(0, L+l+0.0001, 0, 0, -1, 0, 6.38135816619016E-04, 2, true, 1, 0);

            featureManager = part.FeatureManager;

            // Параметры для кругового массива
            int totalInstances = OriginalCircularPatternInstanceCount; // Общее количество экземпляров

            IFeature swFeature = featureManager.FeatureCircularPattern(totalInstances, 2 * Math.PI / totalInstances, true, "dsas");

            // Проверка результата
            if (swFeature != null)
            {
                bodyName1 = swFeature.Name;

                Console.WriteLine("Круговой паттерн успешно создан.");
            }
            else
            {
                Console.WriteLine("Ошибка при создании кругового паттерна.");
            }

            part.ClearSelection2(true);

            part.ActivateSelectedFeature();

            // Снова выбираем первое тело  
            part.Extension.SelectByID2(cutName2, "BODYFEATURE", 0, 0, 0, false, 4, null, 0);
            part.Extension.SelectByRay(0, L + l + 0.0001, 0, 0, -1, 0, 6.38135816619016E-04, 2, true, 1, 0);

            featureManager = part.FeatureManager;


            swFeature = featureManager.FeatureCircularPattern(totalInstances, 2 * Math.PI / totalInstances, true, "dsas");

            // Проверка результата
            if (swFeature != null)
            {
                bodyName2 = swFeature.Name;
            }
            else
            {
                Console.WriteLine("Ошибка при создании кругового паттерна.");
            }

            part.ClearSelection2(true);

            // Выбор плоскости "Сверху"
            bool selectionStatus = part.Extension.SelectByID2("Сверху", "PLANE", 0, 0, 0, false, 0, null, 0);

            // Вставка эскиза
            part.SketchManager.InsertSketch(true);
            string sketch8Name = GetLastFeatureName();
            part.ClearSelection2(true);

            // Создание первой линии
            part.SketchManager.CreateLine(0, 0, 0, 0.0, -d / 2 / 1000, 0.0);
            part.SketchManager.CreateLine(0, 0, 0, d / 2/ 1000, 0.0, 0.0);

            // Переключение в режим выбора
            part.SetPickMode();
            part.ClearSelection2(true);

            // Выбор линии и плоскости
            selectionStatus = part.Extension.SelectByID2($"Line2@{sketch8Name}", "EXTSKETCHSEGMENT", 2.38502738235455E-03, 4.63036289311793E-04, 0, true, 0, null, 0);
            selectionStatus = part.Extension.SelectByID2("Сверху", "PLANE", 0, 0, 0, true, 1, null, 0);

            // Вставка опорной плоскости
            IFeature myRefPlane = part.FeatureManager.InsertRefPlane(4, 0, 2, 0, 0, 0);
            part.ClearSelection2(true);
            part.SketchManager.InsertSketch(false);

            // Выбор новой плоскости
            selectionStatus = part.Extension.SelectByID2(myRefPlane.Name, "PLANE", 0, 0, 0, false, 0, null, 0);

            // Вставка эскиза
            part.SketchManager.InsertSketch(true);
            string sketch9Name = GetLastFeatureName();
            part.ClearSelection2(true);

            f2 = f2/1000; // задавать 
            
            // Создание линий в новом эскизе
            Point point = CalculatePoint(new Point(0, 0), f2, angle4);
            part.SketchManager.CreateLine(0, 0, 0, point.X, point.Y, 0);
            Point point2 = CalculatePoint(new Point(0, 0), CalculateHypotenuse(d / 2 / 1000, angle3), angle3);
            part.SketchManager.CreateLine(point.X, point.Y, 0, d / 2 / 1000, point2.Y, 0);
            part.SketchManager.CreateLine(d / 2 / 1000, point2.Y, 0, d / 2 / 1000, 0, 0);
            part.SketchManager.CreateLine(d / 2 / 1000, 0, 0, 0, 0, 0);

            // Завершение эскиза
            part.ClearSelection2(true);
            part.SketchManager.InsertSketch(false);

            selectionStatus = part.Extension.SelectByID2(sketch9Name, "SKETCH", 0, 0, 0, false, 0, null, 0); // Профиль
            selectionStatus = part.Extension.SelectByID2(sketch8Name, "SKETCH", 0, 0, 0, true, 0, null, 0); // Траектория

            // Создаем определение для выреза по траектории
            var swFeatData2 = featureManager.CreateDefinition((int)swFeatureNameID_e.swFmSweepCut);

            // Настройка параметров выреза
            swFeatData2.AdvancedSmoothing = false;
            swFeatData2.AlignWithEndFaces = 0;
            swFeatData2.AssemblyFeatureScope = true;
            swFeatData2.AutoSelect = true;
            swFeatData2.AutoSelectComponents = true;
            swFeatData2.D1ReverseTwistDir = false;
            swFeatData2.Direction = -1; // Направление выреза
            swFeatData2.EndTangencyType = 0;
            swFeatData2.FeatureScope = true;
            swFeatData2.MergeSmoothFaces = true;
            swFeatData2.PathAlignmentType = 10; // Тип выравнивания пути
            swFeatData2.PropagateFeatureToParts = false;
            swFeatData2.StartTangencyType = 0;
            swFeatData2.ThinFeature = false; // Не использовать тонкий вырез
            swFeatData2.ThinWallType = 0;
            swFeatData2.TwistControlType = 0; // Тип управления скручиванием
            swFeatData2.SetTwistAngle(0); // Угол скручивания
            swFeatData2.SetWallThickness(true, 0); // Толщина стенки (если ThinFeature = true)

            // Создание выреза
            Feature myFeature222 = featureManager.CreateFeature(swFeatData2);

            if (myFeature222 == null)
            {
                SetLastError("Ошибка при выполнении выреза. Проверьте параметры и геометрию 3.");
                return null;
            }

            cutName3 = myFeature222.Name;
            part.ClearSelection2(true);
            part.Extension.SelectByRay(0, L + l + 0.0001, 0, 0, -1, 0, 6.38135816619016E-04, 2, true, 1, 0);
            selectionStatus = part.Extension.SelectByID2(cutName3, "BODYFEATURE", 0, 0, 0, true, 4, null, 0);

            swFeature = featureManager.FeatureCircularPattern(totalInstances, 2 * Math.PI / totalInstances, true, "dss");
            if (swFeature == null)
            {
                SetLastError("Ошибка при создании кругового массива для третьего выреза.");
                return null;
            }

            bodyName4 = swFeature.Name;

            return new string[] { bodyName1, bodyName2, bodyName3, bodyName4 };
        }

        private void Clear()
        {
            List<Feature> features = GetAllFeatures();

            // Удаление элементов, начиная с последнего
            part.ClearSelection2(true);
            part.SketchManager.InsertSketch(false);
            DeleteFeaturesFromBottom(part, features);

            Console.WriteLine("Файл полностью очищен.");
        }

        private List<Feature> GetAllFeatures()
        {
            List<Feature> features = new List<Feature>();
            Feature swFeature = part.FirstFeature() as Feature;

            while (swFeature != null)
            {
                features.Add(swFeature);
                swFeature = swFeature.GetNextFeature() as Feature;
            }

            return features;
        }

        private void DeleteFeaturesFromBottom(ModelDoc2 swModel, List<Feature> features)
        {

            // Проходим по списку в обратном порядке
            for (int i = features.Count - 1; i >= 0; i--)
            {
                Feature swFeature = features[i];

                try
                {
                    // Выделение элемента
                    bool selectionSuccess = swFeature.Select2(false, 0);

                    if (selectionSuccess)
                    {
                        // Удаление элемента
                        swModel.Extension.DeleteSelection2((int)swDeleteSelectionOptions_e.swDelete_Absorbed);
                        Console.WriteLine($"Элемент '{swFeature.Name}' удален.");
                    }
                    else
                    {
                        Console.WriteLine($"Не удалось выделить элемент '{swFeature.Name}'.");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Ошибка при удалении элемента '{swFeature.Name}': {ex.Message}");
                }
            }
        }

        private bool TryBuildCylinders(float d, float d1, int l, int L, float l3)
        {
            d = d / 1000 / 2;
            d1 = d1 / 1000 / 2;
            float l2 = l / 1000f;
            float L2 = L / 1000f;
            l3 = l3 / 1000f;

            // Выбор плоскости "Сверху"
            part.Extension.SelectByID2("Сверху", "PLANE", 0, 0, 0, false, 0, null, 0);
            part.SketchManager.InsertSketch(true);
            part.ClearSelection2(true);

            // Создание круга
            sketchSegment = part.SketchManager.CreateCircle(0, 0, 0, d, 0, 0);

            // Установка вида "Триметрия"
            part.ShowNamedView2("*Триметрия", (int)swStandardViews_e.swIsometricView);
            part.ViewZoomtofit2();

            Feature myFeature = part.FeatureManager.FeatureExtrusion2(
                true, false, false, 0, 0, l2, 0, false, false, false, false,
                0, 0, false, false, false, false,
                true, true, true, 0, 0, false);

            part.SelectionManager.EnableContourSelection = false;
            part.ClearSelection2(true);

            selectionStatus = part.Extension.SelectByID2("Сверху", "PLANE", 0, 0, 0, true, 0, null, 0);
            Feature plane = featureManager.InsertRefPlane(8, l2, 0, 0, 0, 0);
            planeName = plane.Name;
            part.ClearSelection2(true); // Очищаем выделение

            selectionStatus = part.Extension.SelectByID2(planeName, "PLANE", 0, 0, 0, false, 0, null, 0);
            part.SketchManager.InsertSketch(true);
            part.ClearSelection2(true);

            // Создание второго круга
            sketchSegment = part.SketchManager.CreateCircle(0, 0, 0, d1, 0, 0);
            myFeature = part.FeatureManager.FeatureExtrusion2(
    true, false, false, 0, 0, l3, 0, false, false, false, false,
    1.74532925199433E-02, 1.74532925199433E-02, false, false, false, false,
    false, true, true, 0, 0, false);

            part.SelectionManager.EnableContourSelection = false;

            part.SelectionManager.EnableContourSelection = false;
            part.ClearSelection2(true);

            selectionStatus = part.Extension.SelectByID2("Сверху", "PLANE", 0, 0, 0, true, 0, null, 0);
            Feature plane2 = featureManager.InsertRefPlane(8, l2 + l3, 0, 0, 0, 0);
            string planeName2 = plane2.Name;
            part.ClearSelection2(true); // Очищаем выделение

            selectionStatus = part.Extension.SelectByID2(planeName2, "PLANE", 0, 0, 0, false, 0, null, 0);
            part.SketchManager.InsertSketch(true);
            part.ClearSelection2(true);

            // Создание второго круга
            sketchSegment = part.SketchManager.CreateCircle(0, 0, 0, d1, 0, 0);
            myFeature = part.FeatureManager.FeatureExtrusion2(
    true, false, false, 0, 0, L2 - l3, 0, false, false, false, false,
    1.74532925199433E-02, 1.74532925199433E-02, false, false, false, false,
    false, true, true, 0, 0, false);

            part.SelectionManager.EnableContourSelection = false;

            bodyName3 = GetLastFeatureName();

            return true;
        }

        private bool TryCreatingCircuit(float d, int l, int angle1, int angle2, float f1, float h, float r)
        {
            d = d / 1000 / 2;
            float l2 = l / 1000f;


            // Выбор плоскости "Сверху" снова
            selectionStatus = part.Extension.SelectByID2("Сверху", "PLANE", 0, 0, 0, false, 0, null, 0);
            part.SketchManager.InsertSketch(true);
            part.ClearSelection2(true);

            // Создание третьего круга
            sketchSegment = part.SketchManager.CreateCircle(0, 0, 0, d, 0, 0);
            part.InsertHelix(false, false, false, true, 1, l2, 0, 0.5, 0, 0);
            helixName1 = GetLastFeatureName(); // имя первой спирали
            part.ClearSelection2(true);

            selectionStatus = part.Extension.SelectByID2("Сверху", "PLANE", 0, 0, 0, false, 0, null, 0);
            part.SketchManager.InsertSketch(true);
            cutSketchName1 = GetLastFeatureName(); //название скетча для выреза

            part.ClearSelection2(true);
            part.SetPickMode();
            angle2 = 90 - angle2;
            f1 = f1/1000;
            r = r / 1000;
            h = h / 1000;

            sketchSegment = part.SketchManager.CreateCenterLine(0, 0, 0, 0, -d, 0);
            sketchSegment = part.SketchManager.CreateLine(0, -d, 0, 0.00005, -d, 0);
            part.ClearSelection2(true);

            Point point = CalculatePoint(new Point(0.00005, -d), f1, angle1);
            sketchSegment = part.SketchManager.CreateLine(0.00005, -d, 0, point.X, point.Y, 0); //угол кромки
            part.ClearSelection2(true);

            Point point1 = CalculatePoint(new Point(0, -d), CalculateHypotenuse(h - r, 15), angle2);
            sketchSegment = part.SketchManager.CreateLine(0, -d, 0, point1.X, point1.Y, 0);   // угол до радиуса

            part.SetPickMode();
            part.ClearSelection2(true);

            double y = point1.Y + r;
            sketchSegment = part.SketchManager.CreateArc(point1.X - r, point1.Y, 0, point1.X - r, y, 0, point1.X, point1.Y, 0, 0);

            double[] points = new double[]
                 {
                     point1.X - r, y, 0,
                     -d/2, -d/2, 0,
                     point.Y, -point.X, 0    
                 };

            sketchSegment = part.SketchManager.CreateSpline(points);

            sketchSegment = part.SketchManager.CreateLine(points[6], points[7], 0, -d * 1.2, 0, 0);
            sketchSegment = part.SketchManager.CreateLine(-d * 1.2, 0, 0, -d * 2, -d * 1.6, 0);
            sketchSegment = part.SketchManager.CreateLine(-d * 2, -d * 1.6, 0, point.X, -d * 2, 0); 
            sketchSegment = part.SketchManager.CreateLine(point.X, -d * 2, 0, point.X, point.Y, 0);  

            part.SketchManager.InsertSketch(false);
            part.ClearSelection2(true);

            return true;
        }

        private bool TryCut()
        {
            selectionStatus = part.Extension.SelectByID2(cutSketchName1, "SKETCH", -6.62686294860348E-03, -0.00643, 0, false, 1, null, 0);
            bool selectionStatus2 = part.Extension.SelectByID2(helixName1, "REFERENCECURVES", 0, 0, 0, true, 4, null, 0);
            featureManager = part.FeatureManager;

            if (selectionStatus && selectionStatus2)
            {
                // Создаем определение для выреза по траектории
                var swFeatData = featureManager.CreateDefinition((int)swFeatureNameID_e.swFmSweepCut);

                // Настройка параметров выреза
                swFeatData.AdvancedSmoothing = false;
                swFeatData.AlignWithEndFaces = 1;
                swFeatData.AssemblyFeatureScope = true;
                swFeatData.AutoSelect = true;
                swFeatData.AutoSelectComponents = true;
                swFeatData.D1ReverseTwistDir = false;
                swFeatData.Direction = -1; // Направление выреза
                swFeatData.EndTangencyType = 0;
                swFeatData.FeatureScope = true;
                swFeatData.MaintainTangency = false;
                swFeatData.MergeSmoothFaces = true;
                swFeatData.PathAlignmentType = 10; // Тип выравнивания пути
                swFeatData.PropagateFeatureToParts = false;
                swFeatData.StartTangencyType = 0;
                swFeatData.ThinFeature = false; // Не использовать тонкий вырез
                swFeatData.ThinWallType = 0;
                swFeatData.TwistControlType = 0; // Тип управления скручиванием
                swFeatData.SetTwistAngle(0); // Угол скручивания
                swFeatData.SetWallThickness(true, 0); // Толщина стенки (если ThinFeature = true)

                // Создание выреза
                Feature myFeature22 = featureManager.CreateFeature(swFeatData);
                if (myFeature22 == null)
                {
                    SetLastError("Ошибка при выполнении выреза. Проверьте параметры и геометрию.");
                    return false;
                }
                else
                {
                    cutName1 = myFeature22.Name;
                    return true;
                }
            }
            else
            {
                SetLastError($"Ошибка при выполнении выреза 1 - не получилось выбрать нужные элементы {selectionStatus}, {selectionStatus2}");
                return false;
            }
        }

        private bool TryCreatingCircuit2(float d, float d1, int l)
        {
            d = d / 1000 / 2;
            d1 = d1 / 1000 / 2;
            float l2 = l / 1000f;


            selectionStatus = part.Extension.SelectByID2(planeName, "PLANE", 0, 0, 0, false, 0, null, 0);
            part.SketchManager.InsertSketch(true);
            part.ClearSelection2(true);

            // Создаем круг
            sketchSegment = part.SketchManager.CreateCircle(0.0, 0.0, 0.0, d * 1.2, 0.001074, 0.0);
            part.InsertHelix(false, false, true, true, 1, 0.1, 0.05, 2, 0.959931, 3.1415926535898); // Вставляем спираль
            helixName2 = GetLastFeatureName(); //имя второй спирали
            part.ClearSelection2(true);

            selectionStatus = part.Extension.SelectByID2(planeName, "PLANE", 0, 0, 0, false, 0, null, 0);

            part.SketchManager.InsertSketch(true);
            cutSketchName2 = GetLastFeatureName(); //имя второго чертежа выреза

            selectionStatus = part.Extension.SelectByRay(0, 0.00005, d*0.8, 0, 1, 0, 0.1, 2, true, 0, 0);     
            selectionStatus = part.Extension.SelectByRay(0, 0.00005, d * 0.8, 0, 0, -1, 0.1, 2, true, 0, 0);
            selectionStatus = part.Extension.SelectByRay(0, 0.00005, d * 0.8, 1, 0, 0, 0.1, 2, true, 0, 0);

            part.Sketch3DIntersections();
            part.ClearSelection2(true);

            ISketch sketch = part.SketchManager.ActiveSketch;
            if (sketch == null)
            {
                SetLastError("Не удалось получить активный эскиз для построения контура.");
                return false;
            }

            object[] sketchPointsObj = sketch.GetSketchPoints2();
            ISketchPoint[] sketchPoints = new ISketchPoint[sketchPointsObj.Length];

            for (int i = 0; i < sketchPointsObj.Length; i++)
            {
                sketchPoints[i] = (ISketchPoint)sketchPointsObj[i];
}

            ISketchPoint leftPoint, rightPoint;
            leftPoint = null; rightPoint = null;

            if (d < d1)
            {
                foreach (var item in sketchPoints)
                {
                    if ((item.X < (d + 0.001)) && (item.Y < (d + 0.001)))
                    {
                        rightPoint = item;
                        break;
                    }

                }

                foreach (var item in sketchPoints)
                {
                    if ((item.X > -(d + 0.001)) && (item.Y > -(d + 0.001)))
                    {
                        leftPoint = item;
                        break;
                    }
                }

                for (int i = 0; i < sketchPoints.Length; i++)
                {
                    if ((sketchPoints[i].Y > rightPoint.Y) && (sketchPoints[i].X < (d + 0.001)) && (sketchPoints[i].Y < (d + 0.001)))
                    {
                        rightPoint = sketchPoints[i];
                    }

                    if ((sketchPoints[i].Y < leftPoint.Y) && (sketchPoints[i].X > -(d + 0.001)) && (sketchPoints[i].Y > -(d + 0.001)))
                    {
                        leftPoint = sketchPoints[i];
                    }
                }
            }
            else
            {
                rightPoint = sketchPoints[0];
                leftPoint = sketchPoints[0];

                for (int i = 0; i < sketchPoints.Length; i++)
                {
                    if (sketchPoints[i].Y > rightPoint.Y)
                    {
                        rightPoint = sketchPoints[i];
                    }

                    if (sketchPoints[i].Y < leftPoint.Y)
                    {
                        leftPoint = sketchPoints[i];
                    }
                }
            }

            sketchSegment = part.SketchManager.CreateLine(rightPoint.X, rightPoint.Y, 0, rightPoint.X * 2, rightPoint.Y * 2, 0);
            sketchSegment = part.SketchManager.CreateLine(rightPoint.X * 2, rightPoint.Y * 2, 0, leftPoint.X * 2, leftPoint.Y * 2, 0);
            sketchSegment = part.SketchManager.CreateLine(leftPoint.X * 2, leftPoint.Y * 2, 0, leftPoint.X, leftPoint.Y, 0);

            // Очистка выделения
            part.ClearSelection2(true);
            part.SketchManager.InsertSketch(false);

            // Выбор эскиза по имени
            selectionStatus = part.Extension.SelectByID2(cutSketchName2, "SKETCH", 0, 0, 0, false, 0, null, 0);
            selectionStatus = part.SelectedFeatureProperties(0, 0, 0, 0, 0, 0, 0, true, false, cutSketchName2);
            part.ClearSelection2(true);

            return true;
        }

        private string GetLastFeatureName()
        {
            Feature lastFeature = null;
            Feature currentFeature = part.FirstFeature() as Feature;

            // Проходим по всем элементам в дереве модели
            while (currentFeature != null)
            {
                lastFeature = currentFeature; // Сохраняем текущий элемент
                currentFeature = currentFeature.GetNextFeature() as Feature; // Переход к следующему элементу
            }

            return lastFeature.Name;
        }

        private void SetLastError(string message)
        {
            lastError = message;
            Console.WriteLine(message);
        }

        private struct Point
        {
            public double X { get; }
            public double Y { get; }

            public Point(double x, double y)
            {
                X = x;
                Y = y;
            }

            public override string ToString()
            {
                return ($"x - {X}, y - {Y}");
            }
        }

        private Point CalculatePoint(Point startPoint, double length, double angleInDegrees)
        {
            // Преобразуем угол из градусов в радианы
            double angleInRadians = angleInDegrees * (Math.PI / 180);

            // Вычисляем координаты конечной точки
            double endX = startPoint.X + length * Math.Cos(angleInRadians);
            double endY = startPoint.Y + length * Math.Sin(angleInRadians);

            return new Point(endX, endY);
        }

        private double CalculateHypotenuse(double adjacentLength, double angleInDegrees)
        {
            // Преобразуем угол из градусов в радианы
            double angleInRadians = angleInDegrees * (Math.PI / 180);

            // Вычисляем длину гипотенузы по формуле: гипотенуза = прилежащий катет / cos(угол)
            double hypotenuseLength = adjacentLength / Math.Cos(angleInRadians);

            return hypotenuseLength;
        }
    }
}
