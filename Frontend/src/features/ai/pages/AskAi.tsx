import React, { useState, useRef, useEffect } from 'react';
import { apiClient } from '../../../api/axios';
import { Bot, User, Send, Sparkles } from 'lucide-react';
import { toast } from 'sonner';

export const AskAi = () => {
    const [question, setQuestion] = useState('');
    const [chat, setChat] = useState<{ role: 'user' | 'ai', content: string }[]>([]);
    const [loading, setLoading] = useState(false);
    const bottomRef = useRef<HTMLDivElement>(null);

    useEffect(() => {
        bottomRef.current?.scrollIntoView({ behavior: 'smooth' });
    }, [chat]);

    const handleAsk = async (e: React.FormEvent) => {
        e.preventDefault();
        if (!question.trim()) return;

        const q = question.trim();
        setChat(prev => [...prev, { role: 'user', content: q }]);
        setQuestion('');
        setLoading(true);

        try {
            const res = await apiClient.post('/ai/ask', { question: q });
            setChat(prev => [...prev, { role: 'ai', content: res.data.data.answer }]);
        } catch {
            toast.error('Failed to get answer from AI');
            setChat(prev => [...prev, { role: 'ai', content: 'Sorry, I encountered an error. Please try again.' }]);
        } finally {
            setLoading(false);
        }
    };

    return (
        <div className="max-w-4xl mx-auto h-[calc(100vh-8rem)] flex flex-col bg-card border border-border rounded-xl shadow-sm overflow-hidden">
            <div className="p-4 border-b border-border bg-muted/30 flex items-center gap-3">
                <div className="bg-primary/10 p-2 rounded-lg">
                    <Sparkles className="h-5 w-5 text-primary" />
                </div>
                <div>
                    <h2 className="font-bold text-lg leading-none">VSBians Assistant</h2>
                    <p className="text-xs text-muted-foreground mt-1">Ask questions about your coursework, schedule, or skills.</p>
                </div>
            </div>

            <div className="flex-1 overflow-y-auto p-4 space-y-4">
                {chat.length === 0 && (
                    <div className="h-full flex flex-col items-center justify-center text-muted-foreground">
                        <Bot className="h-16 w-16 mb-4 text-primary/20" />
                        <p>Hi! I'm your personalized AI Assistant.</p>
                        <p className="text-sm mt-1">What can I help you with today?</p>
                    </div>
                )}

                {chat.map((msg, idx) => (
                    <div key={idx} className={`flex gap-3 max-w-[85%] ${msg.role === 'user' ? 'ml-auto flex-row-reverse' : ''}`}>
                        <div className={`shrink-0 w-8 h-8 rounded-full flex items-center justify-center ${msg.role === 'user' ? 'bg-primary text-primary-foreground' : 'bg-secondary text-secondary-foreground'}`}>
                            {msg.role === 'user' ? <User className="h-4 w-4" /> : <Bot className="h-4 w-4" />}
                        </div>
                        <div className={`p-3 rounded-lg text-sm whitespace-pre-wrap ${msg.role === 'user' ? 'bg-primary text-primary-foreground rounded-tr-none' : 'bg-muted rounded-tl-none border border-border'}`}>
                            {msg.content}
                        </div>
                    </div>
                ))}
                {loading && (
                    <div className="flex gap-3 max-w-[85%]">
                        <div className="shrink-0 w-8 h-8 rounded-full flex items-center justify-center bg-secondary text-secondary-foreground">
                            <Bot className="h-4 w-4" />
                        </div>
                        <div className="p-3 rounded-lg bg-muted rounded-tl-none border border-border text-sm flex items-center gap-2">
                            <span className="animate-pulse">Thinking...</span>
                        </div>
                    </div>
                )}
                <div ref={bottomRef} />
            </div>

            <div className="p-4 bg-muted/20 border-t border-border">
                <form onSubmit={handleAsk} className="flex gap-2 relative">
                    <input
                        value={question}
                        onChange={e => setQuestion(e.target.value)}
                        placeholder="Ask about your assignments, skills, or what to learn next..."
                        className="flex-1 border border-input rounded-full pl-4 pr-12 py-2.5 text-sm bg-background shadow-sm focus:outline-none focus:ring-1 focus:ring-primary"
                        disabled={loading}
                    />
                    <button
                        type="submit"
                        disabled={loading || !question.trim()}
                        className="absolute right-1 top-1 h-8 w-8 bg-primary text-primary-foreground rounded-full flex items-center justify-center disabled:opacity-50 transition-opacity"
                    >
                        <Send className="h-4 w-4 -ml-0.5" />
                    </button>
                </form>
            </div>
        </div>
    );
};
