// pages/product/detail.js
const app = getApp();
Page({
  data: { product: null, quantity: 1 },
  async onLoad({ id }) {
    const p = await app.get(`/products/${id}`).catch(() => null);
    if (p) this.setData({ product: { ...p, imageUrl: p.imageUrl || `/assets/images/banner_vegetables.jpg` } });
  },
  onQtyChange(e) {
    const delta = e.currentTarget.dataset.delta;
    this.setData({ quantity: Math.max(1, this.data.quantity + delta) });
  },
  onAddToCart() {
    app.addToCart(this.data.product, this.data.quantity);
    wx.showToast({ title: '已加入购物车', icon: 'success' });
  },
  onBuyNow() {
    app.addToCart(this.data.product, this.data.quantity);
    wx.setStorageSync('checkoutItems', [{ ...this.data.product, quantity: this.data.quantity }]);
    wx.navigateTo({ url: '/pages/checkout/checkout' });
  }
});
