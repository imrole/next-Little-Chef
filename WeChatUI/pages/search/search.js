// pages/search/search.js
const app = getApp();
Page({
  data: { keyword: '', products: [], loading: false },
  onLoad({ keyword }) {
    if (keyword) { this.setData({ keyword }); this.doSearch(keyword); }
  },
  onInput(e) { this.setData({ keyword: e.detail.value }); },
  onSearch() { this.doSearch(this.data.keyword); },
  async doSearch(kw) {
    this.setData({ loading: true });
    const res = await app.get('/products', { keyword: kw, pageSize: 20 }).catch(() => ({ items: [] }));
    this.setData({ products: res?.items || [], loading: false });
  },
  onProductTap(e) { wx.navigateTo({ url: `/pages/product/detail?id=${e.currentTarget.dataset.id}` }); }
});
