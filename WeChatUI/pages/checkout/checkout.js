// pages/checkout/checkout.js - 结算页
const app = getApp();

Page({
  data: {
    items: [],
    address: '',
    subtotal: 0,
    shippingFee: 0,
    tax: 2.00,
    total: 0,
    submitting: false
  },

  onLoad() {
    const items = wx.getStorageSync('checkoutItems') || [];
    const subtotal = items.reduce((s, i) => s + i.price * i.quantity, 0);
    const total = subtotal + this.data.shippingFee + this.data.tax;
    this.setData({ items, subtotal: subtotal.toFixed(2), total: total.toFixed(2) });
  },

  onAddressInput(e) { this.setData({ address: e.detail.value }); },

  async onPlaceOrder() {
    if (!this.data.address) {
      wx.showToast({ title: '请填写收货地址', icon: 'none' }); return;
    }
    this.setData({ submitting: true });
    const orderItems = this.data.items.map(i => ({ productId: i.id, quantity: i.quantity }));
    const order = await app.post('/orders', {
      items: orderItems,
      shippingAddress: this.data.address,
      shippingFee: this.data.shippingFee
    }).catch(e => { wx.showToast({ title: '下单失败，请重试', icon: 'none' }); return null; });

    this.setData({ submitting: false });
    if (order) {
      // 清空购物车
      const cart = app.getCart().filter(i => !this.data.items.find(o => o.id === i.id));
      app.saveCart(cart);
      wx.redirectTo({ url: `/pages/order/detail?id=${order.id}` });
    }
  }
});
