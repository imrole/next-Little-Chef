// pages/order/order.js
const app = getApp();
Page({
  data: { orders: [], activeTab: '全部', tabs: ['全部', '待付款', '待发货', '待收货', '已完成'] },
  onShow() { this.loadOrders(); },
  async loadOrders() {
    const res = await app.get('/orders/my').catch(() => ({ items: [] }));
    this.setData({ orders: res?.items || [] });
  },
  onTabChange(e) { this.setData({ activeTab: e.currentTarget.dataset.tab }); },
  onOrderTap(e) { wx.navigateTo({ url: `/pages/order/detail?id=${e.currentTarget.dataset.id}` }); }
});
