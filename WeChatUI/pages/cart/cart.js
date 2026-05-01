// pages/cart/cart.js - 购物车页
const app = getApp();

Page({
  data: {
    cartItems: [],
    total: 0,
    shippingFee: 0,
    selectedAll: true
  },

  onShow() {
    this.loadCart();
  },

  loadCart() {
    const cart = app.getCart();
    const total = cart.reduce((s, i) => s + i.price * i.quantity, 0);
    this.setData({
      cartItems: cart.map(i => ({ ...i, selected: true })),
      total: total.toFixed(2)
    });
  },

  onQuantityChange(e) {
    const { index, delta } = e.currentTarget.dataset;
    const cart = [...this.data.cartItems];
    cart[index].quantity += delta;
    if (cart[index].quantity <= 0) {
      cart.splice(index, 1);
    }
    app.saveCart(cart);
    const total = cart.filter(i => i.selected).reduce((s, i) => s + i.price * i.quantity, 0);
    this.setData({ cartItems: cart, total: total.toFixed(2) });
  },

  onDelete(e) {
    const { index } = e.currentTarget.dataset;
    const cart = [...this.data.cartItems];
    cart.splice(index, 1);
    app.saveCart(cart);
    const total = cart.filter(i => i.selected).reduce((s, i) => s + i.price * i.quantity, 0);
    this.setData({ cartItems: cart, total: total.toFixed(2) });
  },

  onSelectItem(e) {
    const { index } = e.currentTarget.dataset;
    const cart = [...this.data.cartItems];
    cart[index].selected = !cart[index].selected;
    const total = cart.filter(i => i.selected).reduce((s, i) => s + i.price * i.quantity, 0);
    this.setData({ cartItems: cart, total: total.toFixed(2) });
  },

  onCheckout() {
    const selected = this.data.cartItems.filter(i => i.selected);
    if (!selected.length) {
      wx.showToast({ title: '请选择商品', icon: 'none' });
      return;
    }
    if (!app.globalData.token) {
      wx.navigateTo({ url: '/pages/login/login' });
      return;
    }
    wx.setStorageSync('checkoutItems', selected);
    wx.navigateTo({ url: '/pages/checkout/checkout' });
  }
});
