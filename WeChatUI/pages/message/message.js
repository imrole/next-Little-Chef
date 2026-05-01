// pages/message/message.js - 消息页
Page({
  data: {
    activeCategory: '全部',
    categories: ['全部', '订单通知', '促销活动', '系统消息'],
    messages: [
      { id: 1, avatar: '/assets/images/avatar_1.jpg', name: 'starryskies23', time: '1d', content: '您的订单已发货，预计3天内到达', tag: 'Button', unread: true, category: '订单通知' },
      { id: 2, avatar: '/assets/images/avatar_2.jpg', name: 'nebulanomad', time: '1d', content: '【限时特惠】新鲜蔬果低至6折，今日截止！', tag: null, unread: false, category: '促销活动' },
      { id: 3, avatar: '/assets/images/avatar_3.jpg', name: 'emberecho', time: '2d', content: '您的评价已获得100积分奖励', tag: null, unread: true, category: '系统消息' },
      { id: 4, avatar: '/assets/images/avatar_4.jpg', name: 'lunavoyager', time: '3d', content: '您关注的商品「有机番茄」已降价10%', tag: null, unread: false, category: '促销活动' },
      { id: 5, avatar: '/assets/images/avatar_5.jpg', name: 'shadowlynx', time: '4d', content: '您的退款已处理，预计1-3个工作日到账', tag: null, unread: false, category: '订单通知' },
      { id: 6, avatar: '/assets/images/avatar_6.jpg', name: 'nebulanomad', time: '5d', content: '新品上架：精选进口水果礼盒，限量发售', tag: null, unread: false, category: '促销活动' },
      { id: 7, avatar: '/assets/images/avatar_7.jpg', name: 'lunavoyager', time: '5d', content: '您的积分即将到期，请及时使用', tag: null, unread: false, category: '系统消息' }
    ]
  },

  onCategoryTap(e) {
    this.setData({ activeCategory: e.currentTarget.dataset.cat });
  },

  get filteredMessages() {
    const cat = this.data.activeCategory;
    return cat === '全部' ? this.data.messages : this.data.messages.filter(m => m.category === cat);
  },

  onLoad() {
    // 过滤后数据
    this.setData({ displayMessages: this.data.messages });
  },

  filterMessages(cat) {
    const filtered = cat === '全部' ? this.data.messages : this.data.messages.filter(m => m.category === cat);
    this.setData({ displayMessages: filtered });
  },

  onCategoryChange(e) {
    const cat = e.currentTarget.dataset.cat;
    this.setData({ activeCategory: cat });
    this.filterMessages(cat);
  }
});
