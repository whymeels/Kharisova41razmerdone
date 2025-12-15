using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace Kharisova41razmer
{
    public partial class ProductPage : Page
    {
        private int totalRecordsCount = 0;
        public static List<Product> CurrentProducts = new List<Product>();
        private User _currentUser;
        private static Dictionary<string, int> _orderItems = new Dictionary<string, int>();
        public static event Action OnCartCleared;

        public static void ClearOrderItems()
        {
            _orderItems.Clear();
            OnCartCleared?.Invoke();
            UpdateOrderButtonVisibilityStatic();
        }
        private static void UpdateOrderButtonVisibilityStatic()
        {

        }

        public ProductPage(User user)
        {
            InitializeComponent();
            _currentUser = user;

            // Подписка на событие очистки корзины
            OnCartCleared += () =>
            {
                Dispatcher.Invoke(() =>
                {
                    ViewOrderBtn.Visibility = Visibility.Collapsed;
                });
            };

            // Проверка при загрузке страницы
            Loaded += (s, e) =>
            {
                if (_orderItems.Count == 0)
                {
                    ViewOrderBtn.Visibility = Visibility.Collapsed;
                }
            };

            // Установка информации о пользователе
            if (user != null)
            {
                FIOTB.Text = "" + user.UserSurname + " " + user.UserName + " " + user.UserPatronymic;
                switch (user.UserRole)
                {
                    case 1:
                        RoleTB.Text = "Администратор"; break;
                    case 2:
                        RoleTB.Text = "Менеджер"; break;
                    case 3:
                        RoleTB.Text = "Клиент"; break;
                }
            }
            else
            {
                FIOTB.Text = "Гость";
                RoleTB.Text = "Гость";
            }

            // Инициализация данных
            var currentProducts = Kharisova41Entities.GetContext().Product.ToList();
            ProductListView.ItemsSource = currentProducts;
            totalRecordsCount = currentProducts.Count;
            ComboType.SelectedIndex = 0;

            UpdateProducts();
            UpdateOrderButtonVisibility();
        }

        public ProductPage()
        {
        }

        public static event EventHandler OrderItemsChanged;

        private static void OnOrderItemsChanged()
        {
            OrderItemsChanged?.Invoke(null, EventArgs.Empty);
        }

        private void AddToOrder(Product product)
        {
            string article = product.ProductArticleNumber;
            if (_orderItems.ContainsKey(article))
            {
                _orderItems[article]++;
            }
            else
            {
                _orderItems[article] = 1;
            }

            MessageBox.Show($"Товар \"{product.ProductName}\" добавлен к заказу");
            OnOrderItemsChanged();
            UpdateOrderButtonVisibility();
        }

        private void UpdateOrderButtonVisibility()
        {
            bool hasItems = _orderItems.Count > 0 && _orderItems.Sum(item => item.Value) > 0;
            ViewOrderBtn.Visibility = hasItems ? Visibility.Visible : Visibility.Collapsed;
        }

        private void UpdateProducts()
        {
            var currentProducts = Kharisova41Entities.GetContext().Product.ToList();

            // Фильтрация по скидке
            if (ComboType.SelectedIndex == 0)
            {
                currentProducts = currentProducts.Where(p => (p.ProductDiscountAmount >= 0 && p.ProductDiscountAmount <= 100)).ToList();
            }
            if (ComboType.SelectedIndex == 1)
            {
                currentProducts = currentProducts.Where(p => (p.ProductDiscountAmount >= 0 && p.ProductDiscountAmount <= 9.99)).ToList();
            }
            if (ComboType.SelectedIndex == 2)
            {
                currentProducts = currentProducts.Where(p => (p.ProductDiscountAmount >= 10 && p.ProductDiscountAmount <= 14.99)).ToList();
            }
            if (ComboType.SelectedIndex == 3)
            {
                currentProducts = currentProducts.Where(p => (p.ProductDiscountAmount >= 15 && p.ProductDiscountAmount <= 100)).ToList();
            }

            // Фильтрация по поиску
            currentProducts = currentProducts.Where(p => p.ProductName.ToLower().Contains(TBoxSearch.Text.ToLower())).ToList();

            // Сортировка по цене
            if (RButtonDown.IsChecked.Value)
            {
                currentProducts = currentProducts.OrderByDescending(p => p.ProductCost).ToList();
            }
            else if (RButtonUp.IsChecked.Value)
            {
                currentProducts = currentProducts.OrderBy(p => p.ProductCost).ToList();
            }

            ProductListView.ItemsSource = currentProducts;
            UpdateRecordCount();
        }

        private void UpdateRecordCount()
        {
            int displayedRecords = ProductListView.Items.Count;
            RecordCountText.Text = displayedRecords.ToString() + " из " + totalRecordsCount.ToString();
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            Manager.MainFrame.Navigate(new AddEditPage());
        }

        private void TBoxSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            UpdateProducts();
        }

        private void ComboType_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateProducts();
        }

        private void RButtonDown_Checked(object sender, RoutedEventArgs e)
        {
            UpdateProducts();
        }

        private void RButtonUp_Checked(object sender, RoutedEventArgs e)
        {
            UpdateProducts();
        }


        private void ViewOrderBtn_Click(object sender, RoutedEventArgs e)
        {
            var selectedOrderProducts = new List<OrderProduct>(); 
            var selectedProducts = new List<Product>();

            foreach (var item in _orderItems)
            {
                var product = Kharisova41Entities.GetContext().Product.FirstOrDefault(p => p.ProductArticleNumber == item.Key);
                if (product != null)
                {
                    selectedProducts.Add(product);
                    var orderProduct = new OrderProduct
                    {
                        ProductArticleNumber = product.ProductArticleNumber,
                        Amount = item.Value
                    };
                    selectedOrderProducts.Add(orderProduct); 
                }
            }

            var orderWindow = new OrderWindow(selectedOrderProducts, selectedProducts, _currentUser);
            orderWindow.Owner = Application.Current.MainWindow;

            orderWindow.Closed += (s, args) =>
            {
                if (orderWindow.DialogResult == true)
                {
                    ClearOrderItems();
                }
                UpdateOrderButtonVisibility();
            };

            orderWindow.ShowDialog();
            UpdateOrderButtonVisibility();
        }

        private void AddToOrderMenuItem_Click(object sender, RoutedEventArgs e)
        {
            if (ProductListView.SelectedItem is Product selectedProduct)
            {
                AddToOrder(selectedProduct);
            }
        }
    }
}