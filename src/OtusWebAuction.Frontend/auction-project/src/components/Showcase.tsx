import Card from 'react-bootstrap/Card';
import {useState, useEffect} from "react";
import {apiFetch} from "../api.ts";
import {Pagination} from "react-bootstrap";

interface  LotShowcaseDto {
    id: number
    lotName: string,
    sellerName: string,
    currentBet: number,
    description: string,
}

interface  LotsShowcaseState{
    page: number;
    pageSize: number;
    error: string | null;
}

interface LotShowCaseResponce{
    lots: LotShowcaseDto[],
    totalCount: number,
}

function  Showcase()
{
    const [page, setPageState] =useState<LotsShowcaseState>({
        page: 1,
        pageSize: 1,
        error: null,
    })
    const [items, setItems] = useState<LotShowCaseResponce>(
        {
            lots: [],
            totalCount: 0,
        }
    );
    const [loading, setLoading] = useState<boolean>(false);

    // Хук useEffect с пустым массивом зависимостей
    // Это гарантирует, что запрос выполнится только один раз — при первом монтировании
    useEffect(() => {
        const controller = new AbortController();
        const pageNumber = page.page;
        const pageSize = page.pageSize;
        async function fetchData() {
            try {
                setLoading(true);
                const query = new URLSearchParams({
                    page: String(pageNumber),
                    pageSize: String(pageSize),
                });
                const response = await apiFetch(`/Lot/GetLotsShowcase?${query}`, {
                    signal: controller.signal,
                });
                if (response.ok) {
                    const data: LotShowCaseResponce = await response.json();
                    setItems(data);
                }
            } catch (error) {
                if (error instanceof DOMException && error.name === 'AbortError') {
                    return;
                }
                const message = error instanceof Error ? error.message : 'Сервер недоступен';
                setPageState(prev => ({ ...prev, error: message }));
            } finally {
                if (!controller.signal.aborted) {
                    setLoading(false);
                }
            }
        }
        void fetchData();
        return () => controller.abort();
    }, [page.page, page.pageSize]);

    return (
        <>
            <section>
                {loading && <p>Загрузка...</p>}
                {page.error !== null && <p>{page.error}</p>}
                {!loading && page.error === null && items.totalCount === 0 && <p>Лотов нет</p>}

                <div className="d-flex flex-wrap justify-content-center gap-3">
                    {items.lots.map(lot => (
                        <Card key={lot.id} style={{width: '18rem'}} className="text-start">
                            <Card.Body>
                                <Card.Title>{lot.lotName}</Card.Title>
                                <Card.Subtitle className="mb-2 text-muted">
                                    {lot.sellerName}
                                </Card.Subtitle>
                                <Card.Text>{lot.description}</Card.Text>
                                <Card.Text>Текущая ставка: {lot.currentBet}</Card.Text>
                            </Card.Body>
                        </Card>
                    ))}
                </div>

                <Pagination className="justify-content-center mt-3">
                    <Pagination.Prev
                        disabled={page.page <= 1 || loading}
                        onClick={() => setPageState(prev => ({ ...prev, pageNumber: page.page - 1}))}
                    />
                    <Pagination.Item active>{page.page}</Pagination.Item>
                    <Pagination.Next
                        disabled={loading ||  page.page * page.pageSize >= items.totalCount}
                        onClick={() => setPageState(prev => ({ ...prev, pageNumber: page.page + 1}))}
                    />
                </Pagination>
            </section>
        </>
    );
}

export default Showcase;