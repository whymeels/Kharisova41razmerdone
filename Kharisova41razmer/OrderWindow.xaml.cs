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
using System.Windows.Shapes;

namespace Kharisova41razmer
{
    /// <summary>
    /// Логика взаимодействия для OrderWindow.xaml
    /// </summary>
    public partial class OrderWindow : Window
    {
        private List<OrderProduct> selectedOrderProducts = new List<OrderProduct>();
        private List<Product> selectedProducts = new List<Product>();
        private Order currentOrder = new Order();
        private User _currentUser;
        private List<Product> selectedOrderProducts1;
        private User currentUser;

        public OrderWindow(List<OrderProduct> selectedOrderProducts, List<Product> selectedProducts, User user)
        {
            InitializeComponent();
            var currentPickups = Kharisova41Entities.GetContext().PickupPoint.ToList();
            PickupPointComboBox.ItemsSource = currentPickups;

            if (user != null)
            {
                ClientNameText.Text = $"{user.UserSurname} {user.UserName} {user.UserPatronymic}";
            }
            else
            {
                ClientNameText.Text = "Гость";
            }
            _currentUser = user;

            // устанавливаем товары
            this.selectedOrderProducts = selectedOrderProducts;
            this.selectedProducts = selectedProducts;

            foreach (Product p in selectedProducts)
            {
                p.Quantity = 1;
                foreach (OrderProduct q in selectedOrderProducts)
                {
                    if (p.ProductArticleNumber == q.ProductArticleNumber)
                        p.Quantity = q.Amount; 
                }
            }

            OrderItemsListView.ItemsSource = selectedProducts;

            DateTime orderDate = DateTime.Now; // дата
            // номер заказа
            var lastOrder = Kharisova41Entities.GetContext().Order.OrderByDescending(o => o.OrderID).FirstOrDefault();
            int newOrderNumber = lastOrder != null ? lastOrder.OrderID + 1 : 1;
            OrderNumberText.Text = newOrderNumber.ToString();
            SetDeliveryDate();
            UpdateTotals();
        }

        public OrderWindow(List<Product> selectedOrderProducts1, List<Product> selectedProducts, User currentUser)
        {
            this.selectedOrderProducts1 = selectedOrderProducts1;
            this.selectedProducts = selectedProducts;
            this.currentUser = currentUser;
        }

        private void SetDeliveryDate()
        {
            bool fastDeliveryPossible = true;
            foreach (Product product in selectedProducts)
            {
                var orderProduct = selectedOrderProducts.FirstOrDefault(op => op.ProductArticleNumber == product.ProductArticleNumber); // Исправлено: product.ProductArticleNumber вместо Product.ProductArticleNumber

                if (orderProduct != null)
                {
                    if (product.ProductQuantityInStock == 0 || orderProduct.Amount > 3) // Исправлено: Count вместо Count()
                    {
                        fastDeliveryPossible = false;
                        break;
                    }
                }
                else
                {
                    fastDeliveryPossible = false;
                    break;
                }
            }

            int deliveryDays = fastDeliveryPossible ? 3 : 6;
            DateTime orderDate = DateTime.Now;
            OrderDateText.Text = orderDate.ToString("dd.MM.yyyy");

            var deliveryDate = orderDate.AddDays(deliveryDays);

            if (DeliveryDateText != null)
            {
                DeliveryDateText.Text = deliveryDate.ToString("dd.MM.yyyy");
            }
            else
            {
                MessageBox.Show($"Дата доставки: {deliveryDate.ToString("dd.MM.yyyy")}");
            }
        }

        private void UpdateTotals()
        {
            decimal totalAmount = 0;
            decimal totalDiscount = 0;

            foreach (Product product in selectedProducts)
            {
                foreach (OrderProduct op in selectedOrderProducts)
                {
                    if (product.ProductArticleNumber == op.ProductArticleNumber)
                    {
                        int quantity = op.Amount; // Исправлено: Count вместо Count()
                        totalAmount += product.ProductCost * quantity;
                        totalDiscount += product.ProductCost * quantity * (product.ProductDiscountAmount / 100m);
                    }
                }
            }

            decimal finalAmount = totalAmount - totalDiscount;
            // TODO: Отобразить суммы в UI элементах
        }

        private void OrderDatePicker_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            SetDeliveryDate();
        }

        private void BtnMinus_Click(object sender, RoutedEventArgs e)
        {
            var prod = (sender as Button).DataContext as Product;
            if (prod == null)
                return;

            if (prod.Quantity > 1)
            {
                prod.Quantity--;
                var selectedOP = selectedOrderProducts.FirstOrDefault(p => p.ProductArticleNumber == prod.ProductArticleNumber);
                if (selectedOP != null)
                {
                    selectedOP.Amount--;
                }
                SetDeliveryDate();
                UpdateTotals();
                OrderItemsListView.Items.Refresh();
            }
        }

        private void BtnPlus_Click(object sender, RoutedEventArgs e)
        {
            var prod = (sender as Button).DataContext as Product;
            if (prod == null) // Исправлено: проверка на null
                return;

            prod.Quantity++;
            var selectedOP = selectedOrderProducts.FirstOrDefault(p => p.ProductArticleNumber == prod.ProductArticleNumber);
            if (selectedOP != null)
            {
                selectedOP.Amount++; // Исправлено: обращаемся напрямую к свойству
            }
            SetDeliveryDate();
            UpdateTotals();
            OrderItemsListView.Items.Refresh();
        }

        private void RemoveItem_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.DataContext is Product product)
            {
                var result = MessageBox.Show("Удалить товар из заказа?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (result == MessageBoxResult.Yes)
                {
                    selectedProducts.Remove(product);
                    var orderProduct = selectedOrderProducts.FirstOrDefault(op => op.ProductArticleNumber == product.ProductArticleNumber);
                    if (orderProduct != null)
                    {
                        selectedOrderProducts.Remove(orderProduct);
                    }

                    if (selectedOrderProducts.Count == 0) // Исправлено: Count вместо Count()
                    {
                        MessageBox.Show("Заказ пуст");
                        // ProductPage.ClearOrderItems(); // Убрано - нужно определить правильный способ очистки
                        this.DialogResult = true; // Исправлено: true вместо result
                        this.Close();
                    }
                    else
                    {
                        OrderItemsListView.ItemsSource = null;
                        OrderItemsListView.ItemsSource = selectedProducts;
                        SetDeliveryDate();
                        UpdateTotals();
                    }
                }
            }
        }

        private void SaveOrderButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (selectedProducts.Count == 0) // Исправлено: Count вместо Count()
                {
                    MessageBox.Show("Добавьте товары в заказ");
                    return;
                }

                if (PickupPointComboBox.SelectedItem == null)
                {
                    MessageBox.Show("Выберите пункт выдачи");
                    return;
                }

                var selectedPoint = PickupPointComboBox.SelectedItem as PickupPoint; // Исправлено: SelectedItem вместо SelectedIndex
                var context = Kharisova41Entities.GetContext();
                DateTime orderDate = DateTime.Now;
                DateTime deliveryDate;

                if (!DateTime.TryParse(DeliveryDateText.Text, out deliveryDate))
                {
                    deliveryDate = orderDate.AddDays(3);
                }

                currentOrder = new Order
                {
                    OrderDate = orderDate,
                    OrderDeliveryDate = deliveryDate,
                    OrderPickupPoint = selectedPoint.PickupPointId,
                    OrderCode = new Random().Next(10000, 999999),
                    OrderStatus = "новый"
                };

                if (_currentUser != null)
                {
                    currentOrder.OrderClient = _currentUser.UserID;
                }
                else
                {
                    currentOrder.OrderClient = null;
                }

                context.Order.Add(currentOrder);
                context.SaveChanges();

                foreach (var op in selectedOrderProducts)
                {
                    op.OrderID = currentOrder.OrderID;
                    context.OrderProduct.Add(op);

                    var product = context.Product.FirstOrDefault(p => p.ProductArticleNumber == op.ProductArticleNumber);
                    if (product != null)
                    {
                        product.ProductQuantityInStock -= op.Amount; // Исправлено: Count вместо Count()
                    }
                }

                context.SaveChanges();
                ProductPage.ClearOrderItems();
                MessageBox.Show($" Заказ №{currentOrder.OrderID} оформлен!\nКод: {currentOrder.OrderCode}", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                this.DialogResult = true;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}\n\nДетали: {ex.InnerException?.Message}", "Ошибка сохранения", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    public partial class Product
    {
        public int Quantity { get; set; }
        public decimal TotalPrice => ProductCost * Quantity;
    }

    public partial class PickupPoint
    {
        public string FullAddress => $"{PickupPointIndex} г. {PickupPointCity}, {PickupPointStreet}, д. {PickupPointHouse}"; // Исправлено: public вместо piblic
    }
}