// pages/index/index.js - 首页
const app = getApp();

Page({
  data: {
    banners: [
      { id: 1, image: '/assets/images/banner_vegetables.jpg', title: '新鲜蔬果 每日直送' },
      { id: 2, image: '/assets/images/banner_meat.jpg', title: '精品肉类 新鲜到家' },
      { id: 3, image: '/assets/images/banner_sale.jpg', title: '限时特惠 低至6折' }
    ],
    categories: [],
    hotProducts: [],
    newProducts: [],
    currentBanner: 0,
    searchKeyword: '',
    loading: true
  },

  onLoad() {
    this.loadData();
  },

  onShow() {
    this.setData({ cartCount: app.globalData.cartCount });
  },

  async loadData() {
    this.setData({ loading: true });
    const [cats, hot, newP] = await Promise.all([
      app.get('/categories'),
      app.get('/products', { pageSize: 6 }),
      app.get('/products', { pageSize: 6 })
    ]).catch(() => [[], { items: [] }, { items: [] }]);

    this.setData({
      categories: cats || [],
      hotProducts: (hot?.items || []).map(p => ({ ...p, imageUrl: p.imageUrl || `/assets/images/product_default.jpg` })),
      newProducts: (newP?.items || []).slice(3).map(p => ({ ...p, imageUrl: p.imageUrl || `/assets/images/product_default2.jpg` })),
      loading: false
    });
  },

  onSearch() {
    if (this.data.searchKeyword.trim()) {
      wx.navigateTo({ url: `/pages/search/search?keyword=${this.data.searchKeyword}` });
    }
  },

  onInputSearch(e) {
    this.setData({ searchKeyword: e.detail.value });
  },

  onCategoryTap(e) {
    const { id } = e.currentTarget.dataset;
    wx.navigateTo({ url: `/pages/category/category?categoryId=${id}` });
  },

  onProductTap(e) {
    const { id } = e.currentTarget.dataset;
    wx.navigateTo({ url: `/pages/product/detail?id=${id}` });
  },

  onAddToCart(e) {
    const product = e.currentTarget.dataset.product;
    app.addToCart(product);
    wx.showToast({ title: '已加入购物车', icon: 'success', duration: 1500 });
    this.setData({ cartCount: app.globalData.cartCount });
  },

  onBannerChange(e) {
    this.setData({ currentBanner: e.detail.current });
  },

  onPullDownRefresh() {
    this.loadData().then(() => wx.stopPullDownRefresh());
  }
});
