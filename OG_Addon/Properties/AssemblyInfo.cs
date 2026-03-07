using MelonLoader;
using System.Reflection;
using System.Runtime.InteropServices;

// Общие сведения об этой сборке предоставляются следующим набором
// набора атрибутов. Измените значения этих атрибутов для изменения сведений,
// связанные со сборкой.
[assembly: MelonInfo(typeof(OG_Addon.Main), "OGPS Addon", OG_Addon.Globals.ADDON_VERSION, "Nekto")]
[assembly: MelonGame("Kukouri", "Pixel Worlds")]
[assembly: MelonAuthorColor(System.ConsoleColor.Red)]
#if DEBUG
#else
[assembly: MelonIncompatibleAssemblies("BMod", "BModP", "AMod", "PenisMod", "penismod")]
[assembly: MelonGameVersion("1.8.20")]
#endif


[assembly: AssemblyTitle("OG_Addon")]
[assembly: AssemblyDescription("")]
[assembly: AssemblyConfiguration("")]
[assembly: AssemblyCompany("Kukouri")]
[assembly: AssemblyProduct("OG_Addon")]
[assembly: AssemblyCopyright("Copyright © Kukouri Mobile Entertainment 2026")]
[assembly: AssemblyTrademark("")]
[assembly: AssemblyCulture("")]

// Установка значения False для параметра ComVisible делает типы в этой сборке невидимыми
// для компонентов COM. Если необходимо обратиться к типу в этой сборке через
// COM, задайте атрибуту ComVisible значение TRUE для этого типа.
[assembly: ComVisible(false)]

// Следующий GUID служит для идентификации библиотеки типов, если этот проект будет видимым для COM
[assembly: Guid("0d13648c-eb9a-4542-95dc-63c22799add0")]

// Сведения о версии сборки состоят из указанных ниже четырех значений:
//
//      Основной номер версии
//      Дополнительный номер версии
//      Номер сборки
//      Редакция
//
// Можно задать все значения или принять номера сборки и редакции по умолчанию 
// используя "*", как показано ниже:
// [assembly: AssemblyVersion("1.0.*")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]
