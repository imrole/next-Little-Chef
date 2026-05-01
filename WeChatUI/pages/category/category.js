// pages/category/category.js
const app = getApp();
Page({
  data: { products: [], categoryName: '', loading: true },
  async onLoad({ categoryId }) {
    const res = await app.get('/products', { categoryId, pageSize: 20 }).catch(() => ({ items: [] }));
    this.setData({ products: res?.items || [], loading: false });
  },
  onProductTap(e) { wx.navigateTo({ url: `/pages/product/detail?id=${e.currentTarget.dataset.id}` }); },
  onAddToCart(e) { app.addToCart(e.currentTarget.dataset.product); wx.showToast({ title: '已加入购物车', icon: 'success' }); }
});
