using HCI_2025_Project_Template.Services;
using HCI_2025_Project_Template.ViewModels;

using System.Windows.Controls;

namespace HCI_2025_Project_Template.Views
{
    /// <summary>
    /// Interaction logic for DocumentListControl.xaml
    /// </summary>
    public partial class DocumentListControl : UserControl
    {
        public DocumentListControl()
        {
            InitializeComponent();
            //DataContext = new DocumentListViewModel(new Services.DocumentListService(), new Services.DocumentTypesService(), new Services.TagService());

            // Kreiraj ViewModels (ili ih dobij iz DI)
            var tagService = new TagService();
            var docTypesService = new DocumentTypesService();
            var docListService = new DocumentListService();
            var documentDetailControl = new DocumentDetailControl();

            var documentListVM = new DocumentListViewModel(
                docListService,
                docTypesService,
                tagService);

            var documentDetailVM = new DocumentDetailViewModel();

            // ⭐ POVEŽI EVENT ⭐
            documentListVM.OnDocumentSelected += (doc) =>
            {
                documentDetailVM.Document = doc;
            };

            // Postavi DataContext
            DataContext = documentListVM;
            documentDetailControl.DataContext = documentDetailVM;
        }
    }
}
